#ifndef YM_RESERVOIR_ATMOSPHERE
#define YM_RESERVOIR_ATMOSPHERE
float ReservoirHash(float2 coordinates)
{
    float3 p = frac(float3(coordinates.xyx) * float3(0.1031, 0.1030, 0.0973));
    p += dot(p, p.yzx + 33.33);
    return frac((p.x + p.y) * p.z);
}

float ReservoirNoise(float2 p)
{
    float2 i = floor(p);
    float2 f = frac(p);
    f = f * f * (3.0 - 2.0 * f);
    return lerp(lerp(ReservoirHash(i), ReservoirHash(i + float2(1,0)), f.x),
                lerp(ReservoirHash(i + float2(0,1)), ReservoirHash(i + 1), f.x), f.y);
}

float ReservoirCloudField(float2 p)
{
    return ReservoirNoise(p) * .55 + ReservoirNoise(p * 2.03 - 11.2) * .28 + ReservoirNoise(p * 4.17 + 17.1) * .17;
}

float3 ReservoirSky(float3 direction)
{
    const float3 eveningDirection = float3(.85,.045,.525);
    float height = direction.y;
    float litHorizon = pow(saturate(dot(direction, eveningDirection)), 6.0) * (1.0 - smoothstep(.02,.33,height));
    float3 horizon = lerp(float3(.71,.60,.72),float3(.94,.73,.67),.78 * litHorizon);
    float3 mauve = float3(.63,.57,.72);
    float3 blue = float3(.31,.42,.63);
    float3 result = lerp(horizon, mauve, smoothstep(-.055,.245,height));
    result = lerp(result, blue, smoothstep(.115,.52,height));

    float bearing = atan2(direction.z, direction.x);
    float2 cloudUV = float2(bearing * 3.1, height * 27.0 + sin(bearing * 2.9));
    float broad = ReservoirCloudField(cloudUV);
    float ribbons = smoothstep(.47,.71,broad) * smoothstep(.0,.08,height) * (1.0 - smoothstep(.29,.61,height));
    float brush = smoothstep(.58,.8,ReservoirNoise(cloudUV * float2(1.65,2.7) + 21.8));
    float3 cloudHue = lerp(float3(.62,.62,.77),float3(.97,.80,.73),litHorizon);
    result = lerp(result, cloudHue, ribbons * .34 + brush * ribbons * .14);
    return result;
}
#endif
