Shader "Yesterday/Title emission mask" { Properties { _MainTex ("Glyph coverage",2D)="black" {} } SubShader { Cull Off ZWrite Off ZTest Always   Pass
  {
   CGPROGRAM
   #include "UnityCG.cginc"
   sampler2D _MainTex;
   float hash(float2 p){float3 h=frac(p.xyx*float3(.1031,.103,.0973));h+=dot(h,h.yzx+33.33);return frac((h.x+h.y)*h.z);}
   #pragma vertex vert_img
   #pragma fragment seed
   float4 seed(v2f_img i):SV_Target
   {
       float mask=tex2D(_MainTex,i.uv).a;
       float n=hash(floor(i.uv*13*39.38));
       return float4(0,0,0,step(.880001,n)*mask);
   }
   ENDCG
  }
 }
}
