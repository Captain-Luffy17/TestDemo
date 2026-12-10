Shader "YesterdaysMe/Reservoir Outdoor Detail"
{
    Properties
    {
        _MainTex ("Color", 2D) = "white" {}
        [Normal] _NormalMap ("Normal", 2D) = "bump" {}
        _RoughnessMap ("Roughness", 2D) = "white" {}
        _Tint ("Dusk tint", Vector) = (1,1,1,1)
        _TileMeters ("Meters per tile", Float) = 2
        _Mapping ("Mapping (0 ground, 1 walls, 2 mesh UV)", Float) = 0
        _NormalStrength ("Normal strength", Range(0,1)) = .4
        _TextureStrength ("Texture strength", Range(0,1)) = .65
        _Wear ("Surface variation", Range(0,1)) = 0
        _Cutoff ("Alpha cutout", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Cull Off
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "UnityCG.cginc"
            #include "ReservoirAtmosphere.cginc"

            sampler2D _MainTex, _NormalMap, _RoughnessMap;
            float4 _Tint;
            float _TileMeters, _Mapping, _NormalStrength, _TextureStrength, _Wear, _Cutoff;

            struct VertexInput
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float4 tangent : TANGENT;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
            };

            struct FragmentInput
            {
                float4 position : SV_POSITION;
                float3 world : TEXCOORD0;
                float3 normal : TEXCOORD1;
                float4 tangent : TEXCOORD2;
                float2 uv : TEXCOORD3;
                float4 color : COLOR;
            };

            FragmentInput Vertex(VertexInput input)
            {
                FragmentInput result;
                result.position = UnityObjectToClipPos(input.vertex);
                result.world = mul(unity_ObjectToWorld, input.vertex).xyz;
                result.normal = UnityObjectToWorldNormal(input.normal);
                result.tangent = float4(mul((float3x3)unity_ObjectToWorld, input.tangent.xyz),
                                        input.tangent.w * unity_WorldTransformParams.w);
                result.uv = input.uv;
                result.color = input.color;
                return result;
            }

            void ReadSurface(float2 uv, out float4 albedo, out float2 gradient, out float roughness)
            {
                albedo = tex2D(_MainTex, uv);
                gradient = UnpackNormal(tex2D(_NormalMap, uv)).xy;
                roughness = tex2D(_RoughnessMap, uv).r;
            }

            void ProjectedSurface(float3 p, float3 n, out float4 albedo, out float3 bump, out float roughness)
            {
                float2 g;
                ReadSurface(p.xz * float2(1,-1), albedo, g, roughness);
                bump = float3(g.x, 0, -g.y);
                if (_Mapping < .5)
                    return;

                float3 weights = pow(abs(n), 5.0);
                weights /= max(dot(weights, 1.0), .001);
                float4 xColor, zColor;
                float2 xGradient, zGradient;
                float xRough, zRough;
                ReadSurface(p.zy * float2(-1,1), xColor, xGradient, xRough);
                ReadSurface(p.xy, zColor, zGradient, zRough);
                albedo = xColor * weights.x + albedo * weights.y + zColor * weights.z;
                roughness = xRough * weights.x + roughness * weights.y + zRough * weights.z;
                bump = float3(0, xGradient.y, -xGradient.x) * weights.x + bump * weights.y
                     + float3(zGradient.x, zGradient.y, 0) * weights.z;
            }

            float4 Fragment(FragmentInput input) : SV_Target
            {
                float3 p = input.world;
                float3 n = normalize(input.normal);
                float3 toEye = _WorldSpaceCameraPos - p;
                float distanceToEye = length(toEye);
                float3 view = toEye / max(distanceToEye, .001);
                float4 albedo;
                float3 bump;
                float roughness;
                if (_Mapping > 1.5)
                {
                    float2 gradient;
                    ReadSurface(input.uv, albedo, gradient, roughness);
                    clip(albedo.a - _Cutoff);
                    if (_Cutoff > 0 && dot(n, view) < 0)
                        n = -n;
                    float3 tangent = normalize(input.tangent.xyz);
                    float3 bitangent = cross(n, tangent) * input.tangent.w;
                    bump = tangent * gradient.x + bitangent * gradient.y;
                }
                else
                {
                    ProjectedSurface(p / max(_TileMeters, .01), n, albedo, bump, roughness);
                    bump -= n * dot(bump, n);
                }

                float3 key = normalize(float3(.58,.48,.66));
                float normalFade = 1.0 - smoothstep(20.0, 100.0, distanceToEye);
                n = normalize(n + bump * _NormalStrength * normalFade);
                float light = saturate(dot(n, key));
                float gloss = 1.0 - roughness;
                float highlight = pow(saturate(dot(n, normalize(key + view))), lerp(7.0, 42.0, gloss));
                float3 texColor = albedo.rgb;
                #ifndef UNITY_COLORSPACE_GAMMA
                texColor = LinearToGammaSpace(texColor);
                #endif

                float3 color;
                if (_Mapping > 1.5)
                {
                    color = texColor * _Tint.rgb * (.72 + .24 * light);
                }
                else
                {
                    float3 base = input.color.rgb * _Tint.rgb;
                    float3 detail = lerp(1.0, .45 + texColor * 1.25, _TextureStrength);
                    float wear = ReservoirCloudField(p.xz * .29 + p.y * .21);
                    float darkerPatches = (wear - .49) * _Wear;
                    color = base * detail * (.91 + .16 * light + darkerPatches);
                }
                color += highlight * gloss * .065 * float3(.69,.73,.86);

                float haze = smoothstep(33.0, 427.0, distanceToEye);
                float drift = ReservoirNoise(p.xz * .038);
                float depth = 1.0 - smoothstep(-8.2 + drift * 2.4, 17.0 + drift * 5.1, p.y);
                float lowMist = smoothstep(30.0, 188.0, distanceToEye) * depth;
                float3 mist = lerp(float3(.42,.49,.68), float3(.57,.56,.70), lowMist);
                color = lerp(color, mist, saturate(haze * .87 + lowMist * .21));
                #ifndef UNITY_COLORSPACE_GAMMA
                color = GammaToLinearSpace(saturate(color));
                #endif
                return float4(color, 1);
            }
            ENDCG
        }
    }
}
