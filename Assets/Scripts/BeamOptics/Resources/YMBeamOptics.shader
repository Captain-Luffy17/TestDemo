Shader "Yesterday/Optics/Warm ribbon"
{
 SubShader
 {
  Tags { "Queue"="Transparent+6" "RenderType"="Transparent" "DisableBatching"="True" }
  Pass
  {
   Cull Off ZWrite Off Blend One OneMinusSrcAlpha
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma target 3.5
   #pragma multi_compile_fog
   #include "UnityCG.cginc"
   float4 _Path[16], _Optics;
   float3 _EndNormal, _GroundNormal;
   float4 _GroundSpot;
   float _Ring, _EndingProgress, _TravelClock, _FloorSpot;
   struct Input {float4 vertex:POSITION; float4 data:TEXCOORD0;};
   struct Interpolated {float4 pos:SV_POSITION; float4 data:TEXCOORD0; float2 extra:TEXCOORD1; float4 screen:TEXCOORD2; UNITY_FOG_COORDS(3)};
   float random1(float x) {return frac(sin(fmod(x, 287.37))*4375.5453);}
   float noise1(float x) {float f=frac(x);return lerp(random1(floor(x)),random1(floor(x)+1),f*f*(3-2*f));}
   float3 safeUnit(float3 a,float3 fallback) {return dot(a,a)>1e-9 ? normalize(a):fallback;}
   float3 pickSide(float3 dir,float3 view,float3 fallback) {return safeUnit(cross(dir,view),fallback);}
   Interpolated vert(Input v)
   {
    Interpolated o; int index=(int)v.data.z, kind=(int)floor(v.data.w);
    float seed=frac(v.data.w)*697.0, segmentSeed=seed+index*23.127;
    float2 uv=v.data.xy;
    float3 pos=_Path[index].xyz;
    float len=_Path[index].w, dustAlpha=1;
    float3 right=UNITY_MATRIX_V[0].xyz, up=UNITY_MATRIX_V[1].xyz;
    float3 view=unity_OrthoParams.w>.5 ? UNITY_MATRIX_V[2].xyz : safeUnit(_WorldSpaceCameraPos-pos,UNITY_MATRIX_V[2].xyz);
    if(kind==0)
    {
     float3 a=pos-_Path[max(0,index-1)].xyz;
     float3 b=(_Path[min(15,index+1)].xyz-pos)*uv.x;
     float3 before=pickSide(a,view,pickSide(b,view,right));
     float3 after=pickSide(b,view,before);
     float3 miter=safeUnit(before+after,before);
     pos+=miter*uv.y*.225*(1+.05*len)/max(.35,dot(miter,before));
    }
    else if(kind==1)
    {
     float3 span=_Path[index+1].xyz-pos;
     float3 axis=safeUnit(span,float3(0,1,0));
     float3 side=pickSide(axis,abs(axis.y)<.85?float3(0,1,0):float3(1,0,0),right);
     float distanceAlong=frac(random1(segmentSeed+3)+_Optics.x*lerp(.02,.05,random1(seed+8))/max(.01,length(span)));
     float radial=sqrt(random1(seed+4));
     float phase=6.283*random1(seed+7)+_Optics.x*.12;
     len+=distanceAlong*length(span);
     pos+=span*distanceAlong+(side*cos(phase)+cross(axis,side)*sin(phase))*.205*(1+.05*len)*radial;
     dustAlpha=(1-.86*radial)*(.65+.35*cos(phase+_Optics.x*.6));
    }
    else if(kind==6)
    {
     float3 across=safeUnit(cross(_GroundNormal,float3(0,0,1)),float3(1,0,0));
     pos=_GroundSpot.xyz+_GroundSpot.w*(across*uv.x+cross(_GroundNormal,across)*uv.y);
    }
    else
    {
     float radius=kind==2?.15:kind==3?.05:kind==4?.075:lerp(.075,.25,_Ring);
     float3 horizontal=right, vertical=up;
     if(kind>=4 && dot(_EndNormal,_EndNormal)>.5)
     {
      // Put the expanding ring on the struck surface. Keep the small impact core readable edge-on.
      pos+=_EndNormal*.008;
      if(kind==5){horizontal=pickSide(_EndNormal,abs(_EndNormal.y)<.85?float3(0,1,0):float3(1,0,0),right);vertical=cross(_EndNormal,horizontal);}
     }
     pos+=(horizontal*uv.x+vertical*uv.y)*radius;
    }
    o.pos=mul(UNITY_MATRIX_VP,float4(pos,1));
    o.screen=ComputeScreenPos(o.pos);
    if(kind==1) o.pos.xy+=uv*(lerp(.5,1.5,random1(seed+11))/_ScreenParams.xy)*o.pos.w;
    o.data=float4(uv,len,kind);o.extra=float2(dustAlpha,0);
    UNITY_TRANSFER_FOG(o,o.pos); return o;
   }
   float hash2(float2 p) { p=frac(p*float2(123.34,345.45)); p+=dot(p,p+34.345); return frac(p.x*p.y); }
   float noise2(float2 p) { float2 i=floor(p),f=frac(p); f=f*f*(3-2*f); return lerp(lerp(hash2(i),hash2(i+float2(1,0)),f.x),lerp(hash2(i+float2(0,1)),hash2(i+1),f.x),f.y); }
   float3 palette(float3 rgb) {
    #ifndef UNITY_COLORSPACE_GAMMA
    return GammaToLinearSpace(rgb);
    #else
    return rgb;
    #endif
   }
   float4 frag(Interpolated i):SV_Target
   {
    float3 cream=palette(float3(1,.913725,.784314)), honey=palette(float3(.909804,.690196,.439216)), ochre=palette(float3(.788235,.643137,.415686));
    float2 uv=i.data.xy; float len=i.data.z, kind=i.data.w;
    float energy=_Optics.z, atten=saturate(1-.015*len);
    float2 screenUV=i.screen.xy/max(.0001,i.screen.w);
    float p=saturate(_EndingProgress);
    if(p>0)
    {
     float bandHeight=lerp(4.0,2.0,saturate((p-.25)/.45));
     float band=floor(screenUV.y*_ScreenParams.y/bandHeight);
     float bandNoise=hash2(float2(band,17.0));
     float tear=saturate((p-.25)/.45);
     float2 tornUV=screenUV+float2((bandNoise-.5)*.012*tear,0);
     float n=noise2(tornUV*float2(8,8))*.55+noise2(tornUV*float2(23,23))*.30+noise2(tornUV*float2(61,61))*.15;
     float g=saturate(dot(tornUV,float2(.7071,-.7071))*.5+.5);
     float signal=n*.65+g*.35;
     clip(signal-p-0.0001);
     // A sparse fraction of scan bands tears away before the slower noise erosion.
     float tearWindow=saturate((p-.25)/.04)*(1-saturate((p-.68)/.08));
     if(tearWindow>0 && bandNoise<.15*tearWindow) discard;
    }
    float alpha=0;float3 rgb=0;
    if(kind<.5)
    {
     float dist=abs(uv.y)*.225;
     float aa=max(.001,fwidth(uv.y)*.1125);
     float core=(1-smoothstep(.01-aa,.01+aa,dist))*max(.6,.95*atten);
     float travel=len-.15*_TravelClock;
     float ripple=.72+.28*(.7*noise1(travel*4.2+uv.y*2)+.3*noise1(travel*14-uv.y*3));
     float inner=.30*exp(-2.8*pow(dist/.05,2))*ripple*atten;
     float outer=.05*exp(-2*pow(dist/.225,2))*(1-smoothstep(.16,.225,dist))*ripple*atten;
     alpha=core+(1-core)*(inner+(1-inner)*outer);
     rgb=cream*core+(1-core)*(honey*inner+(1-inner)*ochre*outer);
    }
    else
    {
     float r=length(uv);
     if(kind<1.5) alpha=(1-smoothstep(.35,1,r))*i.extra.x*.95*atten;
     else if(kind<2.5) alpha=.35*_Optics.w*exp(-3.1*r*r)*(1-smoothstep(.73,1,r));
     else if(kind<4.5) alpha=(kind<3.5?.4:1)*.95*exp(-3*r*r)*(1-smoothstep(.7,1,r));
     else if(kind>5.5) alpha=.42*_FloorSpot*_Optics.w*exp(-3.6*r*r)*(1-smoothstep(.7,1,r));
     else alpha=.5*(1-_Ring)*(1-smoothstep(.035,.17,abs(r-.82)));
     rgb=(kind<1.5?cream:lerp(cream,honey,saturate(r)))*alpha;
    }
    if(alpha<.0001) discard;
    float3 fogged=rgb/max(alpha,.0001);
    UNITY_APPLY_FOG(i.fogCoord,fogged);
    return float4(fogged*alpha*energy*_Optics.y,alpha*_Optics.y);
   }
   ENDCG
  }
 }
}
