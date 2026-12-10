Shader "Yesterday/Ghost/Light erosion" {
 Properties { _BodyColor("Ghost tint", Color)=(.61,.75,.71,.65) _P("Front",Range(0,1))=0 _Radius("Radius",Float)=1 _HitPoint("Beam hit",Vector)=(0,0,0,1) _Echo("Contour opacity",Float)=0 }
 SubShader { Tags {"Queue"="Transparent+1" "RenderType"="Transparent" "DisableBatching"="True"}
 CGINCLUDE
 #include "UnityCG.cginc"
 float4 _BodyColor,_HitPoint; float _P,_Radius,_Echo;
 struct data { float4 vertex:POSITION; float3 normal:NORMAL; }; struct vary { float4 pos:SV_POSITION; float3 world:TEXCOORD0; float3 norm:TEXCOORD1; };
 float hash(float3 v) { v=frac(v*.1031); v+=dot(v,v.yzx+33.33); return frac((v.x+v.y)*v.z); }
 float noise3(float3 p) { float3 a=floor(p),f=frac(p); f=f*f*(3-2*f);
 return lerp(lerp(lerp(hash(a),hash(a+float3(1,0,0)),f.x),lerp(hash(a+float3(0,1,0)),hash(a+float3(1,1,0)),f.x),f.y),lerp(lerp(hash(a+float3(0,0,1)),hash(a+float3(1,0,1)),f.x),lerp(hash(a+float3(0,1,1)),hash(a+1),f.x),f.y),f.z); }
 float front(float3 w) { float d=saturate(distance(w,_HitPoint.xyz)/_Radius); float n=noise3(w*6)*.6+noise3(w*19)*.4;
 // Near the impact, the radial envelope pins the first opening to the actual hit.
 return saturate(d*.45+(1-n)*.55*smoothstep(0,.35,d)); }
 vary vert(data v) { vary o;o.world=mul(unity_ObjectToWorld,v.vertex).xyz; o.norm=UnityObjectToWorldNormal(v.normal); o.pos=UnityObjectToClipPos(v.vertex);
 float2 dir=mul((float3x3)UNITY_MATRIX_V,o.norm).xy; dir/=max(.001,length(dir));float edge=(1-saturate(abs(front(o.world)-_P)/.08))*step(.001,_P);
 o.pos.xy+=dir*(2/_ScreenParams.xy)*o.pos.w*(edge*.5);return o; }
 ENDCG
 Pass { Cull Back ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 float4 frag(vary i):SV_Target {float f=front(i.world);float live=smoothstep(_P-.10,_P+.10,f); if(_P<=0)live=1;if(_P>=.999 || f<_P-.10)live=0;
 float edge=(1-smoothstep(.02,.08,abs(f-_P)))*step(.001,_P);float shade=.68+.32*saturate(dot(normalize(i.norm),normalize(float3(-.4,.7,-.4))));
 return float4(lerp(_BodyColor.rgb*shade,float3(.878,.659,.361),edge),live*lerp(_BodyColor.a,.96,edge)); }
 ENDCG }
 // Mark just this silhouette, draw a one-pixel shell outside it, then clear its stencil bit.
 Pass { Cull Back ZWrite Off ColorMask 0 Stencil { Ref 64 ReadMask 64 WriteMask 64 Comp Always Pass Replace } }
 Pass { Cull Front ZWrite Off Blend SrcAlpha OneMinusSrcAlpha Stencil { Ref 64 ReadMask 64 Comp NotEqual }
 CGPROGRAM
 #pragma vertex shell
 #pragma fragment frag
 vary shell(data v) {vary o=vert(v);float2 dir=mul((float3x3)UNITY_MATRIX_V,o.norm).xy;o.pos.xy+=dir/max(.001,length(dir))*2/_ScreenParams.xy*o.pos.w;return o;}
 float4 frag(vary i):SV_Target {return float4(.616,.749,.706,_Echo);}
 ENDCG }
 Pass { Cull Back ZWrite Off ColorMask 0 Stencil { Ref 0 WriteMask 64 Comp Always Pass Replace } }
 } }
