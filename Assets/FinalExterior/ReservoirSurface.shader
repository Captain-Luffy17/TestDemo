Shader "YesterdaysMe/Reservoir Surface"
{
    Properties
    {
        _WallConcrete ("Building concrete", 2D) = "gray" {}
        [Normal] _WallNormal ("Building concrete normal", 2D) = "bump" {}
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
            #include "Assets/InteriorWeathering/ReservoirWallWeathering.cginc"

            struct VertexInput
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float4 color : COLOR;
            };
            struct FragmentInput
            {
                float4 position : SV_POSITION;
                float3 world : TEXCOORD0;
                float3 normal : TEXCOORD1;
                float4 color : COLOR;
            };

            FragmentInput Vertex(VertexInput input)
            {
                FragmentInput result;
                result.position = UnityObjectToClipPos(input.vertex);
                result.world = mul(unity_ObjectToWorld, input.vertex).xyz;
                result.normal = UnityObjectToWorldNormal(input.normal);
                result.color = input.color;
                return result;
            }

            float3 WaterColor(float3 p, float3 viewDirection)
            {
                float2 drift = p.xz;
                float rippleX = sin(drift.x * 1.45 + drift.y * 2.1) * .012 + sin(drift.y * 4.4) * .008;
                float rippleZ = sin(drift.x * 3.1 - drift.y * .91) * .018 + cos(drift.y * 2.29) * .010;
                float3 surfaceNormal = normalize(float3(rippleX, 1, rippleZ));
                float3 ray = reflect(-viewDirection, surfaceNormal);
                float angle = saturate(dot(viewDirection, surfaceNormal));
                float fresnel = .36 + .62 * pow(1.0 - angle, 3.15);
                float glimmer = smoothstep(.62,.82,ReservoirNoise(drift * float2(.62,2.8)));
                float3 stillWater = float3(.20,.26,.36);
                float3 sky = ReservoirSky(ray) * float3(.86,.9,.97);
                return lerp(stillWater, sky, fresnel) + glimmer * float3(.055,.052,.047) * fresnel;
            }

            float3 SurfaceColor(FragmentInput input, float3 viewDirection, float kind)
            {
                float3 p = input.world;
                float3 normal = normalize(input.normal);
                float3 base = input.color.rgb;
                float litFace = saturate(dot(normal, normalize(float3(.58,.48,.66))));
                if (kind < .5)
                {
                    float core = smoothstep(.33,.68,ReservoirNoise(p.xz * 44 + p.y * 9));
                    return lerp(float3(.98,.69,.38),float3(1,.887,.66),.45 + core * .23);
                }
                if (kind < 1.5)
                    return WaterColor(p, viewDirection);

                // Age only the loading facade and the exposed doorway. Keep distant structures
                // on the original, simpler surface treatment.
                if (kind < 4.5)
                {
                    float loading = step(13.68,p.x) * step(p.x,14.98) * step(-18.55,p.z) * step(p.z,6.58)
                                  * smoothstep(2.1,4.5,p.y) * step(p.y,7.40);
                    float doorway = step(16.40,p.x) * step(p.x,18.02) * smoothstep(-64.0,-62.28,p.z)
                                  * (1.0-smoothstep(-58.86,-56.9,p.z))
                                  * smoothstep(21.1,22.8,p.y) * (1.0-smoothstep(25.72,26.30,p.y));
                    float age = max(loading, doorway);
                    if (kind > 2.5 && age > .001)
                    {
                        float4 profile = doorway > loading ? float4(23.30,.36,.69,.87) : float4(5.40,.61,.97,.92);
                        float3 relief;
                        float3 oldWall = ReservoirWallMaterial(p,normal,profile,relief);
                        float light = saturate(dot(normalize(normal+relief),normalize(float3(.58,.48,.66))));
                        return lerp(base * (.85 + litFace*.18),oldWall * (.79 + .21*light),age);
                    }
                }

                if (kind < 2.5)
                {
                    float folds = ReservoirCloudField(p.xz * float2(.078,.061));
                    float grit = ReservoirNoise(p.xz * .81 + p.y * .23);
                    float slope = 1.0 - smoothstep(.49,.88,abs(normal.y));
                    float stone = ReservoirNoise(p.xz * .108 + p.y * .2);
                    float strata = sin(p.y * 1.25 + stone * 4.7) * slope * .028;
                    float shorelineDistance = (p.y + 8.1 + folds*.55) * 2.7;
                    float shoreline = exp(-shorelineDistance * shorelineDistance);
                    float height = smoothstep(-7.0,35.0,p.y);
                    float3 rockTint = lerp(float3(.05,.027,.011),float3(.005,.015,.034),height);
                    return (base + rockTint * (folds-.30) + strata + shoreline *.022)
                         * (.80 + litFace * .16 + folds * .19 + grit *.062 - slope*.038);
                }
                if (kind < 3.5)
                {
                    float2 face = float2(p.x*.86 + p.z*.64, p.y);
                    float patches = ReservoirCloudField(face * 1.23);
                    float rainRuns = smoothstep(.45,.82,ReservoirCloudField(face * float2(4.4,.36)));
                    float grain = ReservoirNoise(face * 16 + p.z * 4);
                    float seam = 1.0 - smoothstep(.008,.019,abs(frac(face.y / .62 + ReservoirNoise(face*.7)*.03) - .5));
                    float runMask = 1.0 - smoothstep(.5,.91,abs(normal.y));
                    return base * (.78 + litFace*.19 + patches*.24 + (grain-.5)*.10 - rainRuns * runMask*.16 - seam*runMask*.038);
                }
                if (kind < 4.5)
                {
                    float rust = smoothstep(.45,.78,ReservoirCloudField(p.xz * 2.8 + p.y * 3.4));
                    float edge = pow(1.0 - saturate(dot(normal, viewDirection)), 2.5);
                    return (base * (.81 + litFace*.20) + edge * float3(.043,.053,.081)) + rust * float3(.070,.032,.015);
                }
                float gravel = ReservoirNoise(p.xz * 5.8);
                return base * (.85 + litFace*.09 + gravel*.16);
            }

            float4 Fragment(FragmentInput input) : SV_Target
            {
                float3 toEye = _WorldSpaceCameraPos - input.world;
                float distanceToEye = length(toEye);
                float3 viewDirection = toEye / max(distanceToEye, .001);
                float kind = floor(input.color.a * 255.0 + .5);
                float3 surface = SurfaceColor(input, viewDirection, kind);
                float distanceHaze = smoothstep(33.0, 427.0, distanceToEye);
                float elevation = input.world.y;
                float drift = ReservoirNoise(input.world.xz * .038);
                float valleyDepth = 1.0-smoothstep(-8.2 + drift*2.4, 17.0 + drift*5.1, elevation);
                float lowMist = smoothstep(30.0,188.0,distanceToEye) * valleyDepth;
                float3 duskHaze = lerp(float3(.42,.49,.68),float3(.57,.56,.70), lowMist);
                float weight = saturate(distanceHaze * .87 + lowMist * .21);
                weight *= kind < .5 ? 0.0 : 1.0;
                float3 result = lerp(surface,duskHaze,weight);

                float3 lamp = float3(21.88,25.07,-57.96);
                float3 lampVector = lamp - input.world;
                float lampRange = length(lampVector);
                float incidence = saturate(dot(normalize(input.normal), lampVector / max(lampRange,.001)));
                float amber = (.08 + incidence * .65) * exp(-lampRange * 1.97);
                if(kind > 1.5)
                    result += float3(.80,.43,.20) * amber;
                #ifndef UNITY_COLORSPACE_GAMMA
                result = GammaToLinearSpace(saturate(result));
                #endif
                return float4(result, 1);
            }
            ENDCG
        }
    }
}
