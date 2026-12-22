Shader "Dokdo/PixelBasalt"
{
 Properties { _MainTex ("Basalt texture", 2D) = "white" {} _TopFace ("Rock top", Float) = 0 }
 SubShader
 {
  Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
  Blend SrcAlpha OneMinusSrcAlpha
  Cull Off ZWrite Off
  Pass
  {
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex); float _TopFace;
   float4 _DokdoDarken; // 시간·날씨: 밤에 어둡게 할 양 (기본 0 = 그대로)
   struct A { float4 positionOS:POSITION; float4 color:COLOR; };
   struct V { float4 positionCS:SV_POSITION; float2 world:TEXCOORD0; float4 color:COLOR; };
   V vert(A v) { V o; float3 w=TransformObjectToWorld(v.positionOS.xyz); o.positionCS=TransformWorldToHClip(w); o.world=w.xy; o.color=v.color; return o; }
   half4 frag(V i):SV_Target
   {
    float2 pixel=floor(i.world*32);
    float2 uv=(fmod(fmod(pixel,float2(32,64))+float2(32,64),float2(32,64))+.5)/float2(32,64);
    if (_TopFace > .5)
    {
     float cell=frac(sin(dot(floor(pixel/3),float2(12.9898,78.233)))*43758.5453);
     float grain=frac(sin(dot(pixel,float2(41.31,17.17)))*15483.27);
     float shade=.055+floor(cell*4)*.012+step(.82,grain)*.018;
     return half4(half3(shade*.95,shade,shade*.94)*(1-_DokdoDarken.rgb),1);
    }
    half4 c=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,uv)*i.color;
    c.rgb*=1-_DokdoDarken.rgb;
    return c;
   }
   ENDHLSL
  }
 }
}
