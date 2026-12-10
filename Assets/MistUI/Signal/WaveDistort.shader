Shader "Yesterday/WaveDistort" {
 Properties { _MainTex("UI capture",2D)="black" {} }
 SubShader { Tags { "Queue"="Transparent" "RenderType"="Transparent" }
 Cull Off ZWrite Off ZTest Always Blend One OneMinusSrcAlpha
 Pass { CGPROGRAM
 #pragma target 3.0

 #pragma vertex vert_img
 #pragma fragment frag
 #include "UnityCG.cginc"
 sampler2D _MainTex;
 float4 _MainTex_TexelSize;
 // x amplitude in pixels, y spatial frequency in radians/pixel, z temporal phase, w block displacement
 float4 _Wave;
 // x split in pixels, y alpha multiplier, z bar progress (-1 off), w bar height in pixels
 float4 _Signal;
 float4 _Bands[6]; // bottom, height, horizontal displacement (physical pixels)
 float _BandCount, _FilmTick;
 float _PagePhase, _TailPhase, _PauseDim, _DrawPageTail;
 #include "DissolveSignal.cginc"
 float4 _DialogueRect;
 float _DialoguePhase, _BurstGain;
 int _LocalCount; float4 _LocalRects[12]; float _LocalPhases[12];
 half4 tearUI(float2 uv, float2 size, float2 px, float phase) {
    float y=floor(uv.y*size.y), band=2*floor(y/7)+step(3,fmod(y,7));
    float4 state=DissolveBand(phase,band,floor(phase*26.4));
    float2 src=uv-float2(state.x*px.x,0);
    half4 ink=tex2D(_MainTex,src);
    if(phase<.15909){half4 r=tex2D(_MainTex,src-float2(6,0)*px), b=tex2D(_MainTex,src+float2(6,0)*px);
       ink=lerp(ink,half4(r.r,ink.g,b.b,max(ink.a,max(r.a,b.a))),.3);}
    return ink*(state.y*smoothstep(-.06,.06,DissolveBoundary(src,state.z)) + state.w*(1-step(1,fmod(y,11))));
 }
 half4 frag(v2f_img i):SV_Target {
    float2 uv=i.uv;
    float2 size=_MainTex_TexelSize.zw, px=1/size;
    UNITY_BRANCH if (_DrawPageTail > .5) return tearUI(uv,size,px,_TailPhase);
    float y=uv.y*size.y;
    float offset=_Wave.w+_Wave.x*sin(y*_Wave.y+_Wave.z);
    [unroll] for(int n=0;n<6;n++){
        float4 band=_Bands[n];
        if(n<_BandCount && y>=band.x && y<band.x+band.y) offset+=band.z;
    }
    float2 sampleUV=uv-float2(offset*px.x,0);
    half4 mid=tex2D(_MainTex,sampleUV);
    half4 red=tex2D(_MainTex,sampleUV-float2(_Signal.x*px.x,0));
    half4 blue=tex2D(_MainTex,sampleUV+float2(_Signal.x*px.x,0));
    half4 ink=lerp(mid,half4(red.r,mid.g,blue.b,max(mid.a,max(red.a,blue.a))),.3)*_Signal.y;
    UNITY_BRANCH if (_PagePhase >= 1) ink=tearUI(uv,size,px,(_PagePhase-1));
    else if (_DialoguePhase>=1 && all(uv>=_DialogueRect.xy) && all(uv<=_DialogueRect.zw)) ink=tearUI(uv,size,px,_DialoguePhase-1);
    else if (_LocalCount > 0) {
        [loop] for(int j=0;j<_LocalCount;j++) {
            float4 area=_LocalRects[j];
            if(all(uv>=area.xy) && all(uv<=area.zw)) { ink=tearUI(uv,size,px,_LocalPhases[j]); break; }
        }
    }
    // Composite grain, scanlines and vignette over both opaque lettering and transparent scene pixels.
    float2 pixel=floor(uv*size);
    float scan=1-step(1,fmod(pixel.y-floor(_FilmTick/4)+12288,3));
    float2 tile=fmod(pixel+floor(_FilmTick/2)*float2(37,59),128);
    float3 hash=frac(tile.xyx*float3(.1031,.1030,.0973)); hash+=dot(hash,hash.yzx+33.33);
    float noise=frac((hash.x+hash.y)*hash.z)*2-1;
    float2 edges=min(uv,1-uv);
    float dark=1-(1-.45*(1-smoothstep(0,.2,min(edges.x,edges.y))))*(1-.08*scan);
    float grain=abs(noise)*.06;
    half3 phosphor=half3(.61569,.74902,.70588);
    #ifndef UNITY_COLORSPACE_GAMMA
    phosphor=GammaToLinearSpace(phosphor);
    #endif
    half film=dark+(1-dark)*grain;
    half4 outColor=ink*(1-film)+half4(phosphor*(noise>0?grain*(1-dark):0),film);
    outColor.a+=(1-outColor.a)*_PauseDim;
    float barY=lerp(size.y-_Signal.w*.5,_Signal.w*.5,saturate(_Signal.z));
    half bar=_Signal.z>=0 && abs(y-barY)<=_Signal.w*.5 ? .18*_BurstGain : 0;
    return outColor*(1-bar)+half4(phosphor*bar,bar);
 }
 ENDCG }
 } }
