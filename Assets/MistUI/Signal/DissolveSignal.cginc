#ifndef YESTERDAY_DISSOLVE_SIGNAL
#define YESTERDAY_DISSOLVE_SIGNAL
float signalHash(float2 p) { float3 h=frac(p.xyx*float3(.1031,.1030,.0973)); h+=dot(h,h.yzx+33.33); return frac((h.x+h.y)*h.z); }
float signalNoise(float2 uv) {
    float2 p=floor(uv), f=frac(uv); f=f*f*(3-2*f);
    return lerp(lerp(signalHash(p),signalHash(p+float2(1,0)),f.x),lerp(signalHash(p+float2(0,1)),signalHash(p+1),f.x),f.y);
}
// x: band offset in pixels, y: stroke alpha, z: erosion threshold, w: afterimage alpha.
// Phase positions are shared by mesh-based title lettering and sampled UI layers.
float4 DissolveBand(float phase,float band,float frame) {
    float split=saturate((phase-.15909)/.40909), seed=signalHash(float2(band,3));
    float dir=seed<.5?-1:1;
    float shift=dir*lerp(30,120,signalHash(float2(band,4)))*.45*split*split;
    float opacity=lerp(1,.55,split);
    if(phase<.15909){shift=fmod(floor(frame*.5),2)<1?-2:2; opacity=lerp(.85,1,signalHash(float2(frame,21)));}
    else if(signalHash(float2(band,2))<.15 && split>signalHash(float2(band,5))*.8) opacity=0;
    float erosion=saturate((phase-.56818)/.29546);
    float tail=saturate((phase-.86364)/.13636);
    return float4(shift,opacity*(1-step(.86364,phase)),erosion,step(.86364,phase)*.25*(1-tail));
}
float DissolveBoundary(float2 uv,float erosion) {
    float grain=.55*signalNoise(uv*8)+.30*signalNoise(uv*23)+.15*signalNoise(uv*61);
    return grain*.65+.35*saturate((uv.x-uv.y+1)*.5)-erosion;
}
#endif
