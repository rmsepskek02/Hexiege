// ============================================================================
// StatusGroundMark.shader
// 상태 이펙트가 바닥에 남기는 자국(독이 떨어진 자리)을 그리는 파티클 셰이더.
//
// 왜 따로 만들었나(초급자용 설명):
//   독 이펙트는 유닛 몸에 가려지지 않게 통째로 카메라 쪽으로 당겨 그린다(EffectPreset 「카메라 쪽 당김」).
//   그러면 바닥 자국까지 발과 다리 위에 그려진다. 그래서 자국만은 몸이 보이는 픽셀을 피해서 그린다.
//   StatusBody.shader가 몸이 보이는 픽셀에 남긴 스텐실 표시(128)를 읽어, 표시가 없는 곳에만 그리면 된다.
//   나머지는 빛을 받지 않는 보통 반투명 그림과 같다(그림 × 파티클 색).
//
// 그리는 순서: StatusBody(2990) → StatusOutline(2991) → 이 셰이더(3000). URP 전용.
// ============================================================================
Shader "Hexiege/VFX/StatusGroundMark"
{
    Properties
    {
        [NoScaleOffset] _BaseMap ("그림", 2D) = "white" {}
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            Name "StatusGroundMark"
            Tags { "LightMode" = "UniversalForward" }

            Blend SrcAlpha OneMinusSrcAlpha, Zero One
            ZWrite Off
            ZTest LEqual
            Cull Off
            Stencil { Ref 128 ReadMask 128 Comp NotEqual }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 2.0
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            struct Attributes
            {
                float4 positionOS : POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.color = input.color;
                output.uv = input.uv;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                return SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv) * input.color;
            }
            ENDHLSL
        }
    }
    Fallback Off
}
