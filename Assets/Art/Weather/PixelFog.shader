Shader "Dokdo/PixelFog"
{
    // 흐림+안개 날씨: 화면을 덮는 도트 안개. 위치는 월드 좌표 기준이라 카메라가 움직여도 안개는 제자리에서 흘러간다.
    Properties
    {
        _MainTex ("Noise", 2D) = "white" {}
        _Color ("Fog color", Color) = (0.90, 0.93, 0.97, 1)
        _Density ("Density", Range(0,1)) = 0
        _Scale ("World scale", Float) = 0.055
        _Offset ("Scroll (xy layer1, zw layer2)", Vector) = (0,0,0,0)
    }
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
            float4 _Color; float _Density; float _Scale; float4 _Offset;
            float4 _DokdoDarken;
            struct A { float4 positionOS:POSITION; };
            struct V { float4 positionCS:SV_POSITION; float2 world:TEXCOORD0; };
            V vert(A v) { V o; float3 w=TransformObjectToWorld(v.positionOS.xyz); o.positionCS=TransformWorldToHClip(w); o.world=w.xy; return o; }
            half4 frag(V i):SV_Target
            {
                float2 p=floor(i.world*16)/16;                       // 16칸 도트로 끊기
                float a=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,p*_Scale+_Offset.xy).a;
                float b=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,p*_Scale*2.3+_Offset.zw).a;
                float n=a*.65+b*.35;
                float cover=smoothstep((1-_Density)*.7,(1-_Density)*.7+.45,n); // 짙을수록 더 넓게 덮음 (가장자리 부드럽게)
                float alpha=(.2+cover*.4)*_Density;                  // 옅은 안개는 화면 전체에 깔림
                alpha=floor(alpha*10+.5)/10;                            // 단계 끊어서 도트 느낌
                return half4(_Color.rgb*(1-_DokdoDarken.rgb*.8), alpha);
            }
            ENDHLSL
        }
    }
}
