#ifndef YM_RESERVOIR_WALL_WEATHERING
#define YM_RESERVOIR_WALL_WEATHERING

#include "Assets/FinalExterior/ReservoirAtmosphere.cginc"

sampler2D _WallConcrete;
sampler2D _WallNormal;

float3 ReservoirWallMaterial(float3 p, float3 normal, float4 profile, out float3 relief)
{
    float3 weights = pow(abs(normal), 5.0);
    weights /= max(dot(weights, 1.0), .001);
    const float tile = .66;
    float2 xProjection = p.zy * tile;
    float2 yProjection = p.xz * tile;
    float2 zProjection = p.xy * tile;
    float3 textureColor = tex2D(_WallConcrete, xProjection).rgb * weights.x
                        + tex2D(_WallConcrete, yProjection).rgb * weights.y
                        + tex2D(_WallConcrete, zProjection).rgb * weights.z;
    float2 dx = UnpackNormal(tex2D(_WallNormal, xProjection)).xy;
    float2 dy = UnpackNormal(tex2D(_WallNormal, yProjection)).xy;
    float2 dz = UnpackNormal(tex2D(_WallNormal, zProjection)).xy;
    relief = float3(0, dx.y, dx.x) * weights.x + float3(dy.x, 0, dy.y) * weights.y
           + float3(dz.x, dz.y, 0) * weights.z;
    relief -= normal * dot(relief, normal);

    #ifndef UNITY_COLORSPACE_GAMMA
    textureColor = LinearToGammaSpace(textureColor);
    #endif
    float grit = dot(textureColor, float3(.22, .69, .09));
    float2 surface = float2(dot(p.xz,float2(.71,.89)),p.y-profile.x);
    float reliefMask = 1.0 - smoothstep(.40, .87, abs(normal.y));
    float broad = ReservoirCloudField(surface * .54 + 3.7);
    float small = ReservoirCloudField(surface * 3.9 - 32.5);
    float noise = ReservoirNoise(surface * 25.0 + p.xz*.8);

    float dampHeight = .32 + broad * .64 + profile.z*.31;
    float moisture = (1.0 - smoothstep(dampHeight - .08, dampHeight + .29, surface.y))
                   * profile.z * reliefMask;
    float rain = smoothstep(.57,.84,ReservoirCloudField(surface * float2(6.8,.49) + 46.3));
    rain *= (.32 + ReservoirNoise(surface * float2(1.8,.67))) * reliefMask;
    float runLength = ReservoirNoise(float2(surface.x * 2.0, 8.41));
    rain *= smoothstep(.04,.38,surface.y + runLength-.25)
          * (1.0-smoothstep(2.0,5.75,surface.y + runLength*1.7)) * profile.w;

    float paintEdge = broad * .55 + small * .37 + noise*.08 - moisture*.31 - rain*.16;
    float cutoff = lerp(.75,.34,profile.y);
    float paint = smoothstep(cutoff,cutoff+.07,paintEdge);
    float peeledLip = smoothstep(cutoff-.038,cutoff,paintEdge) - paint;
    float3 stone = float3(.456,.475,.501) + (grit-.54)*.80 + (broad-.5)*.112 + (noise-.5)*.043;
    float3 oldPaint = float3(.365,.423,.399) + (grit-.54)*.33 + (broad-.5)*.072 + (noise-.5)*.028;
    float3 color = lerp(stone,oldPaint,paint);
    float corrosion = smoothstep(.585,.77,small + rain*.3)
                    * smoothstep(.40,.63,broad) * profile.w;
    color += corrosion*lerp(float3(.113,.037,.006),float3(.039,.006,-.017),paint);
    color -= moisture*float3(.132,.139,.137) + rain*float3(.115,.119,.119);
    color += peeledLip * float3(.055,.055,.047) * profile.w;

    float salt = (1.0 - smoothstep(.035,.137,abs(surface.y - dampHeight*.78 - (small-.5)*.21)))
               * smoothstep(.42,.69,small*.56+noise*.44) * moisture;
    color += salt * float3(.27,.265,.218);

    float crackRow = surface.y * 4.4;
    float crackColumn = floor(surface.x * .88);
    float kink = lerp(ReservoirHash(float2(crackColumn,floor(crackRow))),
                      ReservoirHash(float2(crackColumn,floor(crackRow)+1)),frac(crackRow));
    float crack = 1.0 - smoothstep(.006,.02,abs(frac(surface.x*.88) - (.17+.41*kink)));
    crack *= smoothstep(.57,.77,ReservoirCloudField(surface * float2(.69,.89) + 7.2)) * reliefMask;
    color -= crack * profile.w * (.045 + noise*.035);

    relief *= .38 + .18*(1-paint);
    return saturate(color);
}
#endif
