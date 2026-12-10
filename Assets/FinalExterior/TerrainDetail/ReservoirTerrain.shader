Shader "YesterdaysMe/Reservoir Terrain"
{
    Properties
    {
        _SiltColor ("Dry silt color", 2D) = "white" {}
        [Normal] _SiltNormal ("Dry silt normal", 2D) = "bump" {}
        _SiltRoughness ("Dry silt roughness", 2D) = "white" {}
        _CracksColor ("Cracked mud color", 2D) = "white" {}
        [Normal] _CracksNormal ("Cracked mud normal", 2D) = "bump" {}
        _CracksRoughness ("Cracked mud roughness", 2D) = "white" {}
        _ScreeColor ("Scree color", 2D) = "white" {}
        [Normal] _ScreeNormal ("Scree normal", 2D) = "bump" {}
        _ScreeRoughness ("Scree roughness", 2D) = "white" {}
        _SlateColor ("Exposed rock color", 2D) = "white" {}
        [Normal] _SlateNormal ("Exposed rock normal", 2D) = "bump" {}
        _SlateRoughness ("Exposed rock roughness", 2D) = "white" {}
        _GroundTint ("Dry basin tint", Vector) = (.46,.425,.43,1)
        _MistTint ("Valley mist tint", Vector) = (.52,.52,.65,1)
        [HideInInspector] _CliffDetail ("Adjacent cliff material", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Cull Off
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "UnityCG.cginc"
            #include "../ReservoirAtmosphere.cginc"

            sampler2D _SiltColor, _SiltNormal, _SiltRoughness;
            sampler2D _CracksColor, _CracksNormal, _CracksRoughness;
            sampler2D _ScreeColor, _ScreeNormal, _ScreeRoughness;
            sampler2D _SlateColor, _SlateNormal, _SlateRoughness;
            float4 _GroundTint, _MistTint;
            float _CliffDetail;

            struct VertexInput
            {
                float4 position : POSITION;
                float3 normal : NORMAL;
                float4 blend : COLOR;
            };

            struct FragmentInput
            {
                float4 position : SV_POSITION;
                float3 world : TEXCOORD0;
                float3 normal : TEXCOORD1;
                float4 blend : TEXCOORD2;
            };

            struct SurfaceSample
            {
                float grain;
                float2 bump;
                float roughness;
            };

            FragmentInput Vertex(VertexInput input)
            {
                FragmentInput output;
                output.position = UnityObjectToClipPos(input.position);
                output.world = mul(unity_ObjectToWorld, input.position).xyz;
                output.normal = UnityObjectToWorldNormal(input.normal);
                output.blend = input.blend;
                return output;
            }

            SurfaceSample SampleSurface(sampler2D colorMap, sampler2D normalMap, sampler2D roughnessMap, float2 uv)
            {
                SurfaceSample surface;
                float3 color = tex2D(colorMap, uv).rgb;
                #ifndef UNITY_COLORSPACE_GAMMA
                color = LinearToGammaSpace(color);
                #endif
                surface.grain = dot(color, float3(.25,.63,.12));
                surface.bump = UnpackNormal(tex2D(normalMap, uv)).xy;
                surface.roughness = tex2D(roughnessMap, uv).r;
                return surface;
            }

            float2 RotateGround(float2 uv)
            {
                return float2(.8*uv.x-.6*uv.y, .6*uv.x+.8*uv.y);
            }

            SurfaceSample Cliffs(float3 position, float3 normal, SurfaceSample wall, out float3 bump)
            {
                float3 weights = pow(abs(normal), 5.0);
                weights /= max(dot(weights,float3(1,1,1)), .001);
                SurfaceSample ground = SampleSurface(_SlateColor, _SlateNormal, _SlateRoughness, RotateGround(position.xz)*.204);
                SurfaceSample flank = SampleSurface(_SlateColor, _SlateNormal, _SlateRoughness,
                    float2(position.x*.93-position.z*.10, position.y+position.x*.125)*.238);
                bump = float3(0.,wall.bump.y,wall.bump.x)*weights.x
                     + float3(ground.bump.x,0.,ground.bump.y)*weights.y
                     + float3(flank.bump.x,flank.bump.y,0.)*weights.z;
                wall.grain = dot(float3(wall.grain,ground.grain,flank.grain),weights);
                wall.roughness = dot(float3(wall.roughness,ground.roughness,flank.roughness),weights);
                return wall;
            }

            float3 OriginalTerrain(float3 p, float light, float slope)
            {
                float2 q = p.xz;
                float folds = ReservoirCloudField(q * float2(.078,.061));
                float grit = ReservoirNoise(q * .81 + p.y * .23);
                float stone = ReservoirNoise(q * .108 + p.y * .2);
                float strata = sin(p.y * 1.25 + stone * 4.7) * slope * .028;
                float waterline = (p.y + 8.1 + folds*.55) * 2.7;
                float pale = exp(-waterline * waterline);
                float height = smoothstep(-7.0,35.0,p.y);
                float3 tint = lerp(float3(.05,.027,.011),float3(.005,.015,.034),height);
                return (float3(.376,.373,.429) + tint * (folds-.30) + strata + pale * .022)
                       * (.80 + light * .16 + folds * .19 + grit * .062 - slope * .038);
            }

            float4 Fragment(FragmentInput input) : SV_Target
            {
                float3 p = input.world;
                float2 q = p.xz;
                float3 n = normalize(input.normal);
                float3 viewRay = _WorldSpaceCameraPos - p;
                float distanceToEye = length(viewRay);
                float3 view = viewRay / max(distanceToEye,.001);
                float3 key = normalize(float3(.58,.48,.66));
                float3 grazing = normalize(float3(.76,.22,-.42));
                float slope = 1.0 - smoothstep(.45,.94,abs(n.y));
                float relief = ReservoirCloudField(q*.064+p.y*.031);
                float regional = ReservoirCloudField(q*.027);
                float earlyFade = 1.0-smoothstep(24.,110.,distanceToEye);
                float textureFade = 1.0-smoothstep(135.,410.,distanceToEye);

                SurfaceSample silt = SampleSurface(_SiltColor, _SiltNormal, _SiltRoughness, RotateGround(q*.247));
                SurfaceSample cracks = SampleSurface(_CracksColor, _CracksNormal, _CracksRoughness, q*.68+float2(.14,.37));
                SurfaceSample scree = SampleSurface(_ScreeColor, _ScreeNormal, _ScreeRoughness, RotateGround(q*.348)+float2(.34,.81));
                float2 terrace = float2(p.z*.93 + p.x*.15, p.y + p.z*.095 + p.x*.055);
                SurfaceSample slate = SampleSurface(_SlateColor, _SlateNormal, _SlateRoughness, terrace*.226);
                float3 slateBump = float3(0.,slate.bump.y,slate.bump.x);
                if (_CliffDetail>.5)
                    slate = Cliffs(p,n,slate,slateBump);

                float wet = smoothstep(.58,.97,input.blend.a)*(1.0-smoothstep(-8.85,-7.85,p.y));
                float mineralBand = smoothstep(.27,.45,input.blend.a)*(1.0-smoothstep(.51,.70,input.blend.a));
                mineralBand *= smoothstep(.24,.58,ReservoirNoise(q*.73));
                float drainage = input.blend.g;
                float channelLip = smoothstep(.10,.22,drainage)*(1.0-smoothstep(.27,.48,drainage));
                float gravel = saturate(input.blend.b*.68 + drainage*.26 + channelLip*.28
                                        + slope*smoothstep(.42,.71,relief)*.71);
                float slab = smoothstep(.95,1.,input.blend.r*input.blend.b);
                float rockBreaks = ReservoirCloudField(terrace*.237);
                float exposed = saturate(input.blend.r * (.51+.62*slope) * (.77+rockBreaks*.44)
                                        + slope*smoothstep(.47,.73,relief)*.32 + slab);
                exposed = lerp(exposed,saturate(input.blend.r*(.94+.25*rockBreaks)+slope*.42),_CliffDetail);
                float bakedClay = smoothstep(.41,.68,ReservoirCloudField(q*.39+2.73));
                bakedClay *= earlyFade * (1.0-wet) * (1.0-slope) * (1.0-gravel) * (1.0-drainage*.55);

                float fineSilt = (silt.grain-.351)*(.67*textureFade);
                float fineCrack = (cracks.grain-.685)*(.96*textureFade);
                float fineScree = (scree.grain-.372)*(.69*textureFade);
                float layer = terrace.y*.53+ReservoirCloudField(terrace*.103)*1.48;
                float bedding = frac(layer);
                float fissure = 1.0-smoothstep(.025,.15,min(bedding,1.0-bedding));
                float breaks = smoothstep(.33,.63,ReservoirCloudField(float2(terrace.x*.132,floor(layer)*.78)));
                float beds = (.045-fissure*.145*breaks)*smoothstep(.26,.68,rockBreaks)*(1.0-slab);
                float fineRock = (slate.grain-.349)*(1.12*textureFade)+beds;
                float3 groundHue = _GroundTint.rgb + (regional-.5)*float3(.095,.085,.079);
                groundHue += (relief-.50)*float3(.078,.076,.069);
                float elevation = smoothstep(-5.5, 31., p.y);
                groundHue = lerp(groundHue, float3(.38,.377,.414)+(regional-.5)*.12, elevation*.73);
                float3 soil = groundHue * (1.0 + fineSilt + bakedClay*(fineCrack-fineSilt)*.87);
                soil = lerp(soil, float3(.471,.45,.461)*(1.0+fineScree), gravel);
                float3 cliffHue = float3(.330,.346,.385)+(relief-.50)*float3(.10,.09,.08);
                float3 stoneHue = lerp(float3(.345,.363,.402),cliffHue,_CliffDetail);
                soil = lerp(soil, stoneHue*(1.0+fineRock*(1.0+_CliffDetail*.13)), exposed);
                soil *= 1.0 - drainage*.14;
                soil = lerp(soil, soil*float3(.73,.78,.84),wet*.73);
                soil += mineralBand * float3(.103,.094,.077);

                float2 flatBump = lerp(silt.bump, cracks.bump, bakedClay*.76);
                flatBump = lerp(flatBump,scree.bump,gravel);
                float3 bump = lerp(float3(flatBump.x,0.,flatBump.y),slateBump,exposed);
                bump -= n*dot(n,bump);
                float3 surfaceNormal = normalize(n + bump*(.13+earlyFade*.28)*textureFade);
                float illumination = saturate(dot(surfaceNormal,key));
                float rockLight = saturate(dot(surfaceNormal,grazing));
                soil *= .81+illumination*.23+rockLight*.09;
                soil *= 1.0 + _CliffDetail*(.15*(illumination-.42) + .11*(rockLight-.22) - .13*drainage);
                float rough = lerp(lerp(lerp(silt.roughness,cracks.roughness,bakedClay),scree.roughness,gravel),slate.roughness,exposed);
                float glint = pow(saturate(dot(surfaceNormal,normalize(key+view))),13.0);
                soil += glint*((1.0-rough)*.018 + wet*.029);

                float groundMask = smoothstep(25.,41.,p.x);
                float3 oldTerrain = OriginalTerrain(p,saturate(dot(n,key)),slope);
                soil = lerp(oldTerrain, soil,max(_CliffDetail,groundMask));
                float baseFeather = _CliffDetail*(1.-smoothstep(-8.65,-3.9,p.y+(relief-.5)*1.5));
                float3 siltAtFoot = groundHue*(1.+fineSilt)*(.81+illumination*.23+rockLight*.09);
                soil = lerp(soil,lerp(oldTerrain,siltAtFoot,groundMask),baseFeather);
                float drift = ReservoirNoise(q*.038);
                float lowFog = (1.0-smoothstep(-9.3+3.*drift,14.+7.*drift,p.y))*smoothstep(35.,188.,distanceToEye);
                float atmosphere = smoothstep(67.,453.,distanceToEye);
                float farCool = smoothstep(135.,405.,distanceToEye)*(1.-lowFog*.62);
                soil = lerp(soil,soil*float3(.83,.91,1.18),farCool*.55);
                float3 fog = lerp(float3(.43,.48,.64), _MistTint.rgb, lowFog);
                float3 result = lerp(soil,fog,saturate(atmosphere*.82+lowFog*.32));
                #ifndef UNITY_COLORSPACE_GAMMA
                result = GammaToLinearSpace(saturate(result));
                #endif
                return float4(result,1.0);
            }
            ENDCG
        }
    }
}
