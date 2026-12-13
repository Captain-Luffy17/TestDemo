Shader "Hidden/Yesterday/World lens" {
Properties { _MainTex("World",2D)="white"{} }
SubShader { Cull Off ZWrite Off ZTest Always
CGINCLUDE
#include "UnityCG.cginc"
sampler2D _MainTex, _BloomTex;
sampler3D _LookLut;
UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);
float4 _MainTex_TexelSize, _FogTint, _HeightFog, _Lens, _Film, _ClipPlanes;
float4 _Clarity; // bank density, relative LUT saturation, far blur, skylight
float4x4 _InvProjection, _CamToWorld;
float3 _ViewOrigin;
float _Phase, _Focus, _FirstPerson, _Temperature;
float hash(float2 p){ return frac(52.9829189*frac(dot(p,float2(.06711056,.00583715)))); }
float smoothNoise(float2 p){float2 a=floor(p),b=frac(p);b=b*b*(3-2*b);return lerp(lerp(hash(a),hash(a+float2(1,0)),b.x),lerp(hash(a+float2(0,1)),hash(a+1),b.x),b.y);}
float2 depthUV(float2 uv){
#if UNITY_UV_STARTS_AT_TOP
 if(_MainTex_TexelSize.y<0) uv.y=1-uv.y;
#endif
 return uv;}
float eye(float2 uv){float raw=SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture,depthUV(uv));
 if(unity_OrthoParams.w<.5) return LinearEyeDepth(raw);
#if defined(UNITY_REVERSED_Z)
 raw=1-raw;
#endif
 return lerp(_ClipPlanes.x,_ClipPlanes.y,raw);}
float3 scene(float2 uv){return tex2D(_MainTex,uv).rgb;}
float4 bright(v2f_img i):SV_Target{float3 c=scene(i.uv);float l=max(c.r,max(c.g,c.b));return float4(c*(max(0,l-_Lens.x)/max(.001,l)),1);}
float4 spread(v2f_img i):SV_Target{float2 r=abs(_MainTex_TexelSize.xy)*(1+3*_Lens.z);return float4((scene(i.uv+r)+scene(i.uv-r)+scene(i.uv+float2(r.x,-r.y))+scene(i.uv+float2(-r.x,r.y)))*.25,1);}
float4 finish(v2f_img i):SV_Target{
 float2 uv=i.uv,px=abs(_MainTex_TexelSize.xy);float z=eye(uv);
 float2 ndc=depthUV(uv)*2-1;
 float4 view=mul(_InvProjection,float4(ndc,0,1)); view.xyz/=view.w;
 float3 origin=_ViewOrigin, ray;
 if(unity_OrthoParams.w>.5){origin+=mul((float3x3)_CamToWorld,float3(view.xy,0));ray=mul((float3x3)_CamToWorld,float3(0,0,-1));}
 else ray=mul((float3x3)_CamToWorld,view.xyz/max(.001,-view.z));
 float3 col=scene(uv);float2 fringe=(uv-.5)*px*_Film.w*5;
 col.r=scene(uv+fringe).r;col.b=scene(uv-fringe).b;
 // Thin-lens circle of confusion, in display pixels. Reject samples across depth discontinuities.
 float focus=_Focus;
 if(_FirstPerson>.5){float subject=eye(float2(.5,.5)); focus=subject<_ClipPlanes.y*.98 ? clamp(subject,1.0,25.0) : _Focus;}
 float blur=min(4.0,abs(z-focus)/max(z,.01)*_ClipPlanes.z*_ClipPlanes.z/(_Lens.w*max(.1,focus-_ClipPlanes.z))/_ClipPlanes.w/px.y);
 if(z>focus) blur*=_Clarity.z;
 if(blur>.15){float3 sum=col;float w=1;[unroll]for(int k=0;k<8;k++){float a=k*.785398;float2 q=uv+float2(cos(a),sin(a))*px*blur;float weight=saturate(1-abs(eye(q)-z)/max(.3,z*.12));sum+=scene(q)*weight;w+=weight;}col=sum/w;}
 // Integrate extinction along the view ray. Below the base plane density stays capped.
 bool skyPixel = z >= _ClipPlanes.y*.98;
 float travel=skyPixel ? 68 : min(z,180),mean=0;[unroll]for(int j=0;j<8;j++){float h=origin.y+ray.y*travel*((j+.5)/8);mean+=exp(-max(0,h-_HeightFog.x)/_HeightFog.z);}
 float2 field=(origin.xz+ray.xz*travel*.5+float2(_Phase*_HeightFog.w,0))*.12;
 float tau=mean*.125*travel*length(ray)*(_HeightFog.y/8)*lerp(.88,1.12,smoothNoise(field));
  // Distant uprights disappear into the bank from the ground up. Keep the cloud opening visible above it.
 float elevation=normalize(ray).y;
 float extinction=skyPixel ? lerp(.98,.08,smoothstep(-.09,.16,elevation)) : 1;
 col=lerp(col,_FogTint.rgb,(1-exp(-tau))*extinction);
  // A low bank of mist collects in the reservoir, outside the playable platforms.
 float3 endPoint=origin+ray*travel;
 float bank=smoothstep(15,35,endPoint.z)*(1-smoothstep(-.6,6.8,endPoint.y+1.7*(smoothNoise(endPoint.xz*.23)-.5)));
 float shoreline=skyPixel ? (1-smoothstep(-.10,.015,elevation))*smoothstep(.3,.82,normalize(ray).z) : bank;
 col=lerp(col,_FogTint.rgb*.94,saturate(shoreline*.97*_Clarity.x));
 if(skyPixel) col*=_Clarity.w;
 col+=tex2D(_BloomTex,uv).rgb*_Lens.y;
 col*=float3(1+_Temperature*.028,1,1-_Temperature*.028);
 float3 gamma=LinearToGammaSpace(max(0,col));
 float3 graded=tex3D(_LookLut,(saturate(gamma)*31+.5)/32).rgb;
 graded=lerp(dot(graded,float3(.2126,.7152,.0722)).xxx,graded,_Clarity.y);
 float vig=smoothstep(1-_Film.y,1,length((uv-.5)*1.414214));
 graded*=1-_Film.x*vig;
 graded+=(hash(floor(uv/px/1.6)+floor(_Phase*12))-.5)*.045*_Film.z;
 return float4(GammaToLinearSpace(saturate(graded)),1);
}
ENDCG
Pass { CGPROGRAM
#pragma vertex vert_img
#pragma fragment bright
ENDCG }
Pass { CGPROGRAM
#pragma vertex vert_img
#pragma fragment spread
ENDCG }
Pass { CGPROGRAM
#pragma target 3.0
#pragma vertex vert_img
#pragma fragment finish
ENDCG }
} }
