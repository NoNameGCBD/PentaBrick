Shader "PentaBrick/ToyBlock"
{
    // 캐주얼 퍼즐 블록: 조명·그림자 없이 단색 면에 같은 색의 진한 둥근 테두리. 면 구분은 테두리와 윗면을 조금 밝힌 고정 톤으로 한다.
    Properties { _BaseColor ("Color", Color) = (1, 1, 1, 1) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" "RenderType"="Opaque" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float top : TEXCOORD1; };
            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.uv = v.uv; // 기본 큐브는 면마다 0..1
                o.top = step(0.5, v.normalOS.y);
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                const float edge = 0.12, radius = 0.16; // 시안 A와 같은 테두리 굵기
                float2 p = abs(i.uv - 0.5);
                float d = length(max(p - (0.5 - edge - radius), 0)) - radius; // 테두리 안쪽 둥근 사각형까지의 거리
                float aa = fwidth(d);
                float outline = smoothstep(-aa, aa, d);
                half3 face = lerp(_BaseColor.rgb, 1, 0.12 * i.top);
                half3 rim = _BaseColor.rgb * 0.55;
                return half4(lerp(face, rim, outline), 1);
            }
            ENDHLSL
        }
    }
}
