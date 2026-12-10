Shader "Yesterday/Damp reservoir concrete" {
 Properties { _MainTex("Original slab",2D)="white"{} _Color("Tint",Color)=(1,1,1,1) }
 SubShader { Tags { "RenderType"="Opaque" }
 CGPROGRAM
 #pragma surface surf Standard fullforwardshadows
 #pragma target 3.0
 sampler2D _MainTex; fixed4 _Color;
 struct Input { float2 uv_MainTex; float3 worldPos; float3 worldNormal; };
 float h(float2 p){return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453);}
 float n(float2 p){float2 i=floor(p),f=frac(p);f=f*f*(3-2*f);return lerp(lerp(h(i),h(i+float2(1,0)),f.x),lerp(h(i+float2(0,1)),h(i+1),f.x),f.y);}
 void surf(Input i,inout SurfaceOutputStandard o){
 float2 p=i.worldPos.xz; float3 v=normalize(_WorldSpaceCameraPos-i.worldPos);
 float layer=.48*n(p*float2(.72,1.6))+.32*n(p*float2(2,6))+.2*n(p*float2(6,18));
 float wet=smoothstep(.35,.65,layer)*smoothstep(.75,.96,i.worldNormal.y);
 float3 r=reflect(-v,normalize(i.worldNormal)); float streak=pow(saturate(dot(r,normalize(float3(-.08,.17,1)))),28);
 o.Albedo=tex2D(_MainTex,i.uv_MainTex).rgb*_Color.rgb*(1-.36*wet);
 o.Emission=float3(.46,.43,.34)*streak*wet*(.3+.7*n(p*float2(4,21)));
 o.Metallic=0; o.Smoothness=.16+.38*wet;
 }
 ENDCG }
 Fallback "Diffuse"
}
