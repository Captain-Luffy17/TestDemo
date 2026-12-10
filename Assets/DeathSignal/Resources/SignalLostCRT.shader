Shader "Yesterday/Signal Lost CRT"
{
    Properties { _MainTex ("Scene", 2D) = "white" {} }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float _Elapsed, _Cover, _Exposure, _Desaturation, _Snow, _Reconnect;

            float hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float staticField(float2 uv, float tick)
            {
                float2 fineCell = floor(uv * float2(1920, 1080) + float2(tick * 31, tick * 17));
                float2 midCell = floor(uv * float2(520, 300) + float2(-tick * 9, tick * 5));
                float2 coarseCell = floor(uv * float2(180, 105) + float2(tick * 3, -tick * 7));
                float fineNoise = hash21(fineCell);
                float midNoise = hash21(midCell);
                float coarseNoise = hash21(coarseCell);
                return saturate(fineNoise * 0.48 + midNoise * 0.32 + coarseNoise * 0.20);
            }

            fixed4 frag(v2f_img i) : SV_Target
            {
                float tick = floor(_Elapsed * 24.0);
                float2 uv = i.uv;

                // A few irregular horizontal rolls create the broad VHS bands in the reference.
                float slowTick = floor(tick * 0.12);
                float broadRow = floor(uv.y * 22.0);
                float broadHash = hash21(float2(broadRow, slowTick));
                float broadTear = (step(0.79, broadHash) - step(0.94, broadHash)) *
                    (hash21(float2(broadRow, 19.0)) * 0.030 - 0.015);
                float scanWarp = sin(uv.y * 92.0 + tick * 0.11) * 0.0016;

                // Sparse, sharp line tears sit over the softer horizontal roll.
                float fineRow = floor(uv.y * 260.0);
                float fineHash = hash21(float2(fineRow, floor(tick * 0.22)));
                float fineTear = step(0.988, fineHash) *
                    (hash21(float2(fineRow, 7.0)) * 0.022 - 0.011);
                float2 signalUv = uv;
                signalUv.x += broadTear + fineTear + scanWarp;
                signalUv = saturate(signalUv);

                float4 scene = tex2D(_MainTex, signalUv);
                float luma = dot(scene.rgb, float3(0.2126, 0.7152, 0.0722));
                float3 graded = lerp(scene.rgb, luma.xxx, saturate(_Desaturation));
                graded *= _Exposure;

                float noise = staticField(signalUv, tick);
                float rollRow = floor(signalUv.y * 34.0);
                float rollNoise = hash21(float2(rollRow, slowTick + 43.0));
                float brightRoll = smoothstep(0.76, 0.94, rollNoise);
                float darkRoll = smoothstep(0.80, 0.97, hash21(float2(rollRow + 8.0, slowTick + 91.0)));
                float trackingLine = step(0.992, hash21(float2(floor(signalUv.y * 520.0), slowTick)));
                float scanline = 0.88 + 0.12 * step(0.5, frac(signalUv.y * 300.0));
                float fineGrain = noise - 0.5;
                float signal = saturate(0.14 + noise * 0.82 + brightRoll * 0.16 + trackingLine * 0.22);

                // Keep the static nearly monochrome and faded green, with dense detail and a deep edge falloff.
                float3 dark = float3(0.006, 0.012, 0.011);
                float3 phosphor = float3(0.36, 0.49, 0.45);
                float3 staticColor = lerp(dark, phosphor, signal);
                staticColor *= scanline * (0.78 + brightRoll * 0.24 - darkRoll * 0.20);
                staticColor += fineGrain * 0.075;
                staticColor += trackingLine * float3(0.12, 0.16, 0.14);

                // The static consumes the picture upward from the lower edge, with a torn boundary.
                float edgeNoise = hash21(float2(floor(uv.x * 190.0), floor(tick * 0.45))) - 0.5;
                float coverEdge = saturate(_Cover + edgeNoise * 0.025 + sin(uv.x * 72.0 + tick) * 0.006);
                float covered = smoothstep(uv.y - 0.003, uv.y + 0.003, coverEdge);
                float cover = saturate(_Cover) * covered;
                float3 color = lerp(graded, staticColor, cover);
                color += fineGrain * saturate(_Snow) * 0.10;

                if (_Reconnect > 0)
                {
                    float reconnectTick = floor(_Reconnect * 24.0);
                    float flash = (reconnectTick == 0 || reconnectTick == 2 || reconnectTick == 4) ? 0.58 : 0.08;
                    float scanY = saturate(_Reconnect / 0.25);
                    float scan = 1.0 - smoothstep(0.001, 0.008, abs(i.uv.y - scanY));
                    float3 boot = lerp(staticColor, graded, saturate(_Reconnect * 3.2));
                    color = lerp(boot, float3(0.62, 0.76, 0.71), flash * 0.28 + scan * 0.32);
                }

                float vignette = smoothstep(0.20, 0.82, distance(i.uv, 0.5));
                color *= 1.0 - vignette * 0.38 * max(_Cover, _Snow);
                return float4(saturate(color), 1.0);
            }
            ENDCG
        }
    }
}
