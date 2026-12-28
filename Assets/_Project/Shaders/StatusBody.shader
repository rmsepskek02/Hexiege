// ============================================================================
// StatusBody.shader
// 상태 이펙트(독 · 힐 · 화상)에 걸린 유닛의 "몸 위에 한 번 더" 그리는 셰이더.
//
// 무엇을 하나(초급자용 설명):
//   유닛의 원래 재질은 건드리지 않는다. 같은 모델을 원래 재질로 그린 다음, 이 재질로 똑같은 자리에 한 번 더 그려
//   아래 두 가지를 얹는다.
//     1) 가장자리 빛: 비스듬히 보이는 면(몸 윤곽 쪽)일수록 효과 색이 밝다. 정면은 그대로라 팀 색이 남는다.
//     2) 그을음(화상만): 원래 색을 어둡게 누른다. 무늬(_NoiseTex)를 써서 얼룩덜룩하다. 색조는 남아 팀을 구분할 수 있다.
//
// 섞는 방식: Blend One SrcAlpha
//   화면 색 = 이 셰이더의 rgb(더할 빛) + 원래 화면 색 × 이 셰이더의 a(남길 비율).
//   a = 1이고 rgb = 0이면 원래 그대로다.
//
// 스텐실(화면 픽셀마다 붙는 작은 표시 칸):
//   몸이 그려진 픽셀에 표시(128)를 남긴다. 바로 다음에 그리는 StatusOutline.shader가 이 표시가 없는 곳에만 선을 그려서
//   몸 안쪽(팔과 몸통이 겹치는 곳 등)에 선이 생기지 않는다.
//
// 그리는 순서: 불투명 물체 → 이 셰이더(큐 2990) → 테두리(2991) → 파티클(3000).
// URP 전용. 그림자 · 깊이 패스가 없어 그림자를 다시 그리지 않는다.
// ============================================================================
Shader "Hexiege/VFX/StatusBody"
{
    Properties
    {
        [Header(Rim light)]
        _RimColorA ("빛 색 A", Color) = (0.6, 0.13, 0.93, 1)
        _RimColorB ("빛 색 B (A와 B가 번갈아 흐른다)", Color) = (0.88, 0.49, 1, 1)
        _RimStrength ("빛 세기", Range(0, 1)) = 0.45
        _RimStart ("빛이 시작되는 비스듬한 정도", Range(0, 0.95)) = 0.35
        _RimPower ("빛이 몰리는 정도", Range(0.5, 6)) = 2.2
        _Pulse ("숨 쉬듯 밝아졌다 어두워지는 폭", Range(0, 0.5)) = 0.12
        _RimBreak ("빛을 무늬로 끊기 (0 = 이어짐, 1 = 끊어짐)", Range(0, 1)) = 0
        [Header(Char)]
        _CharBase ("그을음 기본 세기", Range(0, 1)) = 0
        _CharNoise ("그을음 무늬 세기", Range(0, 1)) = 0
        _CharDark ("가장 그을린 곳의 밝기", Range(0, 1)) = 0.26
        [NoScaleOffset] _NoiseTex ("무늬(회색)", 2D) = "gray" {}
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-10" "RenderType" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            Name "StatusBody"
            Tags { "LightMode" = "UniversalForward" }

            Blend One SrcAlpha, Zero One
            ZWrite Off
            ZTest LEqual
            Offset -1, -1   // 원래 몸과 깊이가 같아 깜빡이는 것을 막으려고 카메라 쪽으로 아주 살짝 당긴다
            Cull Back
            Stencil { Ref 128 WriteMask 128 Comp Always Pass Replace }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 2.0
            #include "StatusBodyCommon.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _RimColorA;
                half4 _RimColorB;
                half _RimStrength;
                half _RimStart;
                half _RimPower;
                half _Pulse;
                half _RimBreak;
                half _CharBase;
                half _CharNoise;
                half _CharDark;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half3 normalWS : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float3 pattern : TEXCOORD2; // xy = 무늬 좌표, z = 몸 안에서의 화면 높이
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.pattern = StatusPattern(input.positionOS.xyz, output.positionWS);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half3 viewDir = GetWorldSpaceNormalizeViewDir(input.positionWS);
                // 0 = 카메라를 똑바로 보는 면, 1 = 옆으로 비껴 보이는 면(몸 윤곽)
                half edge = 1.0h - saturate(dot(normalize(input.normalWS), viewDir));
                half rim = pow(saturate((edge - _RimStart) / (1.0h - _RimStart)) + 0.0001h, _RimPower) * _RimStrength;
                rim *= 1.0h - _Pulse + _Pulse * sin(_Time.y * TWO_PI);
                rim *= lerp(1.0h, StatusEmber(input.pattern.xy), _RimBreak);
                half3 rimColor = lerp(_RimColorA.rgb, _RimColorB.rgb, StatusFlow(input.pattern.z));

                // 그을음: 세기가 1에 가까울수록 원래 밝기의 _CharDark배까지 어두워진다
                half noise = SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, input.pattern.xy).r;
                half keep = lerp(1.0h, _CharDark, saturate(_CharBase + _CharNoise * noise));

                return half4(rimColor * rim, keep * (1.0h - rim));
            }
            ENDHLSL
        }
    }
    Fallback Off
}
