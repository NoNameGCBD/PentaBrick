Shader "PentaBrick/ArcadeBackdrop"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Background" "RenderType"="Opaque" }
        Pass
        {
            Cull Off ZWrite Off ZTest LEqual
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };
            Varyings Vert(Attributes v)
            {
                Varyings o; o.positionCS = TransformObjectToHClip(v.positionOS.xyz); o.uv = v.uv; return o;
            }
            // 모눈 용지: 화면 높이의 1/25 간격 가는 선, 다섯 칸마다 굵은 선. 화면 가운데를 기준으로 맞춘다(UI 메뉴 화면의 모눈과 같은 규칙).
            float GridLine(float2 px, float cell, float width)
            {
                float2 d = abs(frac(px / cell + 0.5) - 0.5) * cell; // 가장 가까운 선까지의 픽셀 거리
                float m = min(d.x, d.y);
                return 1 - smoothstep(width * 0.5, width * 0.5 + 1, m);
            }
            half4 Frag(Varyings i) : SV_Target
            {
                float2 px = i.positionCS.xy - _ScreenParams.xy * 0.5;
                float cell = _ScreenParams.y / 25;
                float scale = _ScreenParams.y / 800;
                float d = saturate(length((i.uv - 0.5) * float2(1.1, 1.0)) * 1.5);
                float3 col = lerp(float3(0.910, 0.937, 0.945), float3(0.855, 0.886, 0.898), smoothstep(0, 1, d)); // #E8EFF1 -> #DAE2E5
                col = lerp(col, float3(0.788, 0.843, 0.863), GridLine(px, cell, 0.8 * scale));       // #C9D7DC
                col = lerp(col, float3(0.722, 0.792, 0.820), GridLine(px, cell * 5, 1.2 * scale));   // #B8CAD1
                #ifndef UNITY_COLORSPACE_GAMMA
                col = SRGBToLinear(col);
                #endif
                return half4(col, 1);
            }
            ENDHLSL
        }
    }
}
