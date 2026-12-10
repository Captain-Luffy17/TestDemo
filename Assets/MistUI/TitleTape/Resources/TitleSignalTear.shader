Shader "Yesterday/Title signal tear"
{
 Properties { _MainTex ("Title mask", 2D) = "white" {} }
 SubShader
 {
  Tags { "Queue"="Transparent" "RenderType"="Transparent" }
  Cull Off ZWrite Off ZTest Always
  CGINCLUDE
  #include "UnityCG.cginc"
  sampler2D _MainTex;
  float4 _Tiles[3];
  float _Elapsed, _Frame;
  #include "../../Signal/DissolveSignal.cginc"
  ENDCG
  Pass
  {
   Blend One OneMinusSrcAlpha
   CGPROGRAM
   #pragma target 3.0
   #pragma vertex vert
   #pragma fragment frag
   struct Input {float4 pos:POSITION; float4 uv:TEXCOORD0; fixed4 code:COLOR;};
   struct Output {float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float4 tile:TEXCOORD1; float alpha:TEXCOORD2; float isTail:TEXCOORD3;};
   Output vert(Input v)
   {
       Output o;
       o.pos=UnityObjectToClipPos(v.pos);
       o.uv=v.uv.xy;
       int textIndex=(int)round(v.code.g*255);
       o.tile=_Tiles[textIndex];
       float seed=round(v.code.r*255)+textIndex*97;
       float tail=step(.5,v.code.b);
       o.isTail=tail;
       float4 state=DissolveBand(_Elapsed/2.2,seed,_Frame);
       float2 offset=float2(state.x,0); o.alpha=state.y;
       if(tail>.5){offset.x=sign(state.x)*(10+saturate((_Elapsed-1.9)/.3)*8);o.alpha=state.w;}
       else if(signalHash(float2(seed,2))>=.15 && signalHash(float2(seed,2))<.25){float t=saturate((_Elapsed-.35)/.9);offset.y=-(v.uv.z+v.uv.w*.72)*t*t;}
       o.pos.xy+=offset*2/_ScreenParams.xy*o.pos.w*float2(1,_ProjectionParams.x);
       return o;
   }
   float4 frag(Output i):SV_Target
   {
       float2 unit=(i.uv-i.tile.xy)/i.tile.zw;
       float2 uv=i.uv;
       float4 ink=tex2D(_MainTex,uv);
       if(_Elapsed>=1.25 && _Elapsed<1.9)
       {
           float progress=saturate((_Elapsed-1.25)/.65);
           float boundary=DissolveBoundary(unit,progress);
           float edge=1-smoothstep(0,.06,abs(boundary));
           uv+=ddx(uv)*sin(unit.y*60+_Elapsed*14)*.4*smoothstep(-.06,.06,boundary);
           uv+=ddy(i.uv)*.5*edge;
           ink=tex2D(_MainTex,uv);
           float3 warm=float3(.7882,.6431,.4157);
           #ifndef UNITY_COLORSPACE_GAMMA
           warm=GammaToLinearSpace(warm);
           #endif
           ink.rgb=lerp(ink.rgb,warm*ink.a,edge);
           ink*=smoothstep(-.06,.06,boundary);
       }
       if(i.isTail>.5) ink=float4(.43,.56,.52,1); return ink*i.alpha;
   }
   ENDCG
  }
 }
}
