Shader "Yesterday/Ghost/Ash specks" { Properties { _MainTex("32px ash",2D)="white"{} }
 SubShader {Tags {"Queue"="Transparent+2" "RenderType"="Transparent"} ZWrite Off Cull Off Blend SrcAlpha OneMinusSrcAlpha
 Pass {CGPROGRAM
 #include "UnityCG.cginc"
 #pragma vertex vert
 #pragma fragment frag
 sampler2D _MainTex; struct a {float4 vertex:POSITION;fixed4 color:COLOR;float2 uv:TEXCOORD0;};struct v {float4 pos:SV_POSITION;fixed4 color:COLOR;float2 uv:TEXCOORD0;};
 v vert(a i){v o;o.pos=UnityObjectToClipPos(i.vertex);o.color=i.color;o.uv=i.uv;return o;} fixed4 frag(v i):SV_Target{return tex2D(_MainTex,i.uv)*i.color;}
 ENDCG } } }
