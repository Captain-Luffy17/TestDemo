Shader "Yesterday/Ending World Dissolve"
{
    Properties { _MainTex("Albedo", 2D) = "white" {} _Color("Tint", Color) = (1,1,1,1) _Progress("Progress", Range(0,1)) = 0 }
    SubShader
    {
        Tags { "Queue"="Geometry" "RenderType"="Opaque" }
        Pass
        {
            Tags {"LightMode"="ForwardBase"}
            ZWrite On Cull Back
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "Lighting.cginc"
            #pragma multi_compile_fog
            sampler2D _MainTex; float4 _MainTex_ST; fixed4 _Color; float _Progress;
            struct appdata { float4 vertex:POSITION; float2 uv:TEXCOORD0; float3 normal:NORMAL; };
            struct v2f { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float4 screen:TEXCOORD1; float3 lit:TEXCOORD2; UNITY_FOG_COORDS(3) };
            v2f vert(appdata v){v2f o;o.pos=UnityObjectToClipPos(v.vertex);o.uv=TRANSFORM_TEX(v.uv,_MainTex);o.screen=ComputeScreenPos(o.pos);float3 n=UnityObjectToWorldNormal(v.normal);o.lit=max(.08,ShadeSH9(float4(n,1)))+saturate(dot(n,_WorldSpaceLightPos0.xyz))*_LightColor0.rgb;UNITY_TRANSFER_FOG(o,o.pos);return o;}
            float hash(float2 p){p=frac(p*float2(123.34,345.45));p+=dot(p,p+34.345);return frac(p.x*p.y);}
            float noise2(float2 p){float2 a=floor(p),f=frac(p);f=f*f*(3-2*f);return lerp(lerp(hash(a),hash(a+float2(1,0)),f.x),lerp(hash(a+float2(0,1)),hash(a+1),f.x),f.y);}
            fixed4 frag(v2f i):SV_Target
            {
                float2 uv=i.screen.xy/max(.0001,i.screen.w);
                float band=hash(float2(floor(uv.y*_ScreenParams.y/3),17))-.5;
                uv.x+=band*.035*_Progress;
                float n=.55*noise2(uv*8)+.30*noise2(uv*23)+.15*noise2(uv*61);
                float signal=uv.y*.78+n*.2+(band+.5)*.02;
                clip(signal-_Progress);
                fixed4 col=tex2D(_MainTex,i.uv+float2(band*.012*_Progress,0))*_Color;
                col.rgb*=i.lit;
                UNITY_APPLY_FOG(i.fogCoord,col);
                return col;
            }
            ENDCG
        }
    }
}
