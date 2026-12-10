Shader "Yesterday/Tape CRT Shutdown"
{
    Properties { [PerRendererData] _MainTex("Last frame",2D)="black"{} _Elapsed("Seconds",Float)=0 }
    SubShader { Tags {"Queue"="Overlay"} Cull Off ZWrite Off ZTest Always
    Pass { CGPROGRAM
    #pragma vertex vert
    #pragma fragment frag
    #include "UnityCG.cginc"
    struct V {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;};
    V vert(appdata_base a){V o;o.pos=UnityObjectToClipPos(a.vertex);o.uv=a.texcoord.xy;return o;}
    sampler2D _MainTex; float _Elapsed;
    float4 frag(V i):SV_Target {
        float2 center=i.uv-.5;
        float p=saturate(_Elapsed/.25);
        float h=lerp(1,1/_ScreenParams.y,p*p);
        float w=lerp(1,1/_ScreenParams.x,saturate((_Elapsed-.25)/.2));
        float inside=step(abs(center.y),max(.5/_ScreenParams.y,h*.5))*step(abs(center.x),w*.5);
        float3 rgb=tex2D(_MainTex,center/float2(w,h)+.5).rgb;
        float3 scanLine=float3(.6157,.749,.706)*.65;
        if(_Elapsed>=.25)rgb=scanLine*(1+(1-saturate((_Elapsed-.25)/.07)))*(1-saturate((_Elapsed-.45)/.15));
        return float4(rgb*inside,1);
    }
    ENDCG } } }
