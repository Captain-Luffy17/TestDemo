Shader "YesterdaysMe/Reservoir Dusk Sky"
{
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "UnityCG.cginc"
            #include "ReservoirAtmosphere.cginc"

            struct VertexInput { float4 position : POSITION; };
            struct FragmentInput { float4 position : SV_POSITION; float3 direction : TEXCOORD0; };

            FragmentInput Vertex(VertexInput input)
            {
                FragmentInput result;
                result.position = UnityObjectToClipPos(input.position);
                result.direction = input.position.xyz;
                return result;
            }

            float4 Fragment(FragmentInput input) : SV_Target
            {
                float3 color = ReservoirSky(normalize(input.direction));
                #ifndef UNITY_COLORSPACE_GAMMA
                color = GammaToLinearSpace(color);
                #endif
                return float4(color, 1);
            }
            ENDCG
        }
    }
}
