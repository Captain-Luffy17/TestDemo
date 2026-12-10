Shader "Yesterday/Tape screen" {
 Properties { _Scan("Scanline", Range(0,1))=.05 _Grain("Grain", Range(0,1))=.04 _Edge("Edge opacity", Range(0,1))=.45 _Tick("Frame", Float)=0 }
 SubShader { Tags { "Queue"="Transparent" "RenderType"="Transparent" } Cull Off ZWrite Off ZTest Always Blend SrcAlpha OneMinusSrcAlpha
 Pass { CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 struct v2f { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; fixed4 tint:COLOR; };
 v2f vert(appdata_full v){ v2f o; o.pos=UnityObjectToClipPos(v.vertex);o.uv=v.texcoord.xy;o.tint=v.color;return o; }
 float _Scan,_Grain,_Edge,_Tick;
 fixed4 frag(v2f i):SV_Target {
    float2 pixel=floor(i.uv*_ScreenParams.xy);
    float scan=1-step(1,fmod(pixel.y-floor(_Tick/4)+12288,3));
    float2 tile=fmod(pixel+floor(_Tick/2)*float2(37,59),128);
    float3 h=frac(tile.xyx*float3(.1031,.1030,.0973));h+=dot(h,h.yzx+33.33);
    float noise=frac((h.x+h.y)*h.z)*2-1;
    float2 edge=min(i.uv,1-i.uv); float vignette=_Edge*(1-smoothstep(0,.2,min(edge.x,edge.y)));
    float dark=1-(1-vignette)*(1-_Scan*scan); float grain=abs(noise)*_Grain;
    float alpha=dark+grain*(1-dark); float shade=noise>0 ? grain*(1-dark)/max(.00001,alpha) : 0;
    return float4(float3(.616,.749,.706)*shade,alpha*i.tint.a);
 }
 ENDCG }
 } }
