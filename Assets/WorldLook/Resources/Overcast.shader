Shader "Yesterday/Overcast sky" {
Properties { _EndingBlack("Ending", Range(0,1))=0  _Horizon("Horizon", Color)=(.722,.769,.749,1) _Zenith("Zenith",Color)=(.431,.478,.463,1) }
SubShader { Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" } Cull Off ZWrite Off
Pass { CGPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "UnityCG.cginc"
struct V { float4 pos:SV_POSITION; float3 dir:TEXCOORD0; };
float _EndingBlack; float4 _Horizon,_Zenith;
V vert(appdata_base a){ V o; o.pos=UnityObjectToClipPos(a.vertex); o.dir=a.vertex.xyz; return o; }
float skyHash(float3 p) {
 p=frac(p*float3(.1031,.11369,.13787)); p+=dot(p,p.yxz+19.19); return frac((p.x+p.y)*p.z);
}
float cloud(float3 p) {
 float3 a=floor(p), f=frac(p); f=f*f*(3-2*f);
 return lerp(lerp(lerp(skyHash(a),skyHash(a+float3(1,0,0)),f.x),lerp(skyHash(a+float3(0,1,0)),skyHash(a+float3(1,1,0)),f.x),f.y),
             lerp(lerp(skyHash(a+float3(0,0,1)),skyHash(a+float3(1,0,1)),f.x),lerp(skyHash(a+float3(0,1,1)),skyHash(a+1),f.x),f.y),f.z);
}
float4 frag(V i):SV_Target {
 float3 dir=normalize(i.dir);
 float3 p=dir*float3(5,11,5)+float3(20,8,14);
 float clouds=.55*cloud(p)+.27*cloud(p*2.09)+.13*cloud(p*4.24)+.05*cloud(p*8.7);
 // A break in the overcast illuminates the gap in the aqueduct. No sun disc.
 float opening=exp(-dot(dir-normalize(float3(-.08,.15,1)),dir-normalize(float3(-.08,.15,1)))*10);
 float3 overcast=lerp(_Horizon.rgb*.84,_Zenith.rgb,smoothstep(.02,.72,dir.y))*(.72+.64*clouds);
 float window=saturate(opening*(1.30-.67*clouds));
 return float4(lerp(lerp(overcast,float3(1.28,1.13,.88),window*window),float3(.0196,.02745,.02745),_EndingBlack),1);
}
ENDCG } } }
