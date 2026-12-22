Shader "Dokdo/PixelCoastWaterTex"
{
    // 동도 바다: 바다 색 그림(_MainTex) 위에 기존 바다와 같은 도트 물결을 얹는다
    Properties { _MainTex ("Water", 2D) = "white" {} _Color ("Tint", Color) = (1,1,1,1) }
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
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            struct A { float4 positionOS:POSITION; float4 color:COLOR; float2 uv:TEXCOORD0; };
            struct V { float4 positionCS:SV_POSITION; float2 world:TEXCOORD0; float4 color:COLOR; float2 uv:TEXCOORD1; };
            float4 _Color;
            float4 _DokdoSeaParallax; // 높이 원근법: 높은 곳에서 바다 물결이 느리게 보이도록 (기본 0)
            float4 _DokdoDarken;   // 시간·날씨: 밤에 어둡게 할 양 (기본 0 = 그대로)
            float4 _DokdoWave;     // 시간·날씨: x=바람으로 앞당긴 물결 위상, y=바람 세기 (기본 0)
            V vert(A v) { V o; float3 w=TransformObjectToWorld(v.positionOS.xyz); o.positionCS=TransformWorldToHClip(w); o.world=w.xy; o.color=v.color*_Color; o.uv=v.uv; return o; }
            half4 frag(V i):SV_Target
            {
                float4 c = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv) * i.color;
                float2 p=floor((i.world-_DokdoSeaParallax.xy)*32)/32;
                float wave=sin(p.y*9+p.x*1.4+_Time.y*1.5+_DokdoWave.x);
                float detail=frac(sin(dot(floor(p*float2(3,18)),float2(12.9898,78.233)))*43758.5453);
                float streak=step(.97-_DokdoWave.y*.05,wave)*step(.78,detail);
                c.rgb*=.94+.06*step(0,wave);
                c.rgb=lerp(c.rgb,float3(.13,.32,.40),streak*.24);
                c.rgb*=1-_DokdoDarken.rgb;
                return c;
            }
            ENDHLSL
        }
    }
}