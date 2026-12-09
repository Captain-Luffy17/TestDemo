Shader "YesterdaysMe/Reservoir Weathered Wall"
{
    Properties
    {
        _WallConcrete ("Reservoir concrete", 2D) = "gray" {}
        [Normal] _WallNormal ("Reservoir concrete normal", 2D) = "bump" {}
        _WallProfile ("Floor height / Paint / Damp / Wear", Vector) = (11.18,.6,.7,.8)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile_fwdbase
            #include "UnityCG.cginc"
            #include "Lighting.cginc"
            #include "AutoLight.cginc"
            #include "ReservoirWallWeathering.cginc"
            float4 _WallProfile;

            struct VertexInput
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float2 texcoord1 : TEXCOORD1;
            };

            struct FragmentInput
            {
                float4 pos : SV_POSITION;
                float3 world : TEXCOORD0;
                float3 normal : TEXCOORD1;
                SHADOW_COORDS(2)
            };

            FragmentInput Vertex(VertexInput v)
            {
                FragmentInput result;
                result.pos = UnityObjectToClipPos(v.vertex);
                result.world = mul(unity_ObjectToWorld,v.vertex).xyz;
                result.normal = UnityObjectToWorldNormal(v.normal);
                UNITY_TRANSFER_SHADOW(result,v.texcoord1);
                return result;
            }

            float4 Fragment(FragmentInput input) : SV_Target
            {
                float3 n = normalize(input.normal);
                float3 bump;
                float3 color = ReservoirWallMaterial(input.world,n,_WallProfile,bump);
                float3 litNormal = normalize(n+bump);
                UNITY_LIGHT_ATTENUATION(attenuation,input,input.world);
                float3 skyKey = normalize(float3(.58,.48,.66));
                float mainLight = saturate(dot(litNormal,normalize(UnityWorldSpaceLightDir(input.world))));
                float indirect = .74 + .13*saturate(dot(litNormal,skyKey));
                color *= indirect + .16*mainLight*attenuation;
                float distanceToEye = distance(_WorldSpaceCameraPos,input.world);
                color = lerp(color,float3(.44,.49,.65),smoothstep(45,430,distanceToEye)*.83);
                #ifndef UNITY_COLORSPACE_GAMMA
                color = GammaToLinearSpace(color);
                #endif
                return float4(color,1);
            }
            ENDCG
        }
        UsePass "Standard/SHADOWCASTER"
    }
    FallBack "Standard"
}
