// ============================================================================
// StatusBody.shader
// 상태 이펙트(독 · 힐 · 화상)에 걸린 유닛의 "몸 위에 한 번 더" 그리는 셰이더.
//
// 무엇을 하나(초급자용 설명):
//   유닛의 원래 재질은 건드리지 않는다. 같은 모델을 원래 재질로 그린 다음, 이 재질로 똑같은 자리에 한 번 더 그려
//   아래 두 가지를 얹는다.
//     1) 가장자리 빛: 비스듬히 보이는 면(몸 윤곽 쪽)일수록 효과 색이 밝다. 정면은 그대로라 팀 색이 남는다.
//     2) 그을음(화상만): 원래 색을 어둡게 누른다. 무늬(_NoiseTex)를 써서 얼룩덜룩하다. 색조는 남아 팀을 구분할 수 있다.
//   독은 위의 두 가지 대신 "흘러내리는 독"을 얹는다(재질의 「흘러내리는 독 켜기」 = _STAIN_ON):
//     머리와 어깨가 끈끈한 독으로 덮이고, 아래 끝이 세로로 갈라지며 천천히 흘러내린다. 몸 아래쪽 옷 색은 남는다.
//     몸의 어디가 위인지는 모델의 넷째 UV 칸에 적어 둔 값으로 안다(UnitOutlineNormalImporter가 가져올 때 적는다).
//       x = 옆 위치, y = 높이(0 = 발밑, 1 = 머리 꼭대기). 몸에 붙은 값이라 걷거나 돌아도 독이 미끄러지지 않는다.
//       무기는 0이 적혀 있어 독이 묻지 않는다.
//     _STAIN_ON이 꺼진 재질(힐 · 화상)은 이 계산을 아예 하지 않는다.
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
        [Header(Dripping poison)]
        [Toggle(_STAIN_ON)] _StainOn ("흘러내리는 독 켜기 (켜면 위의 빛 · 그을음 대신 독을 그린다)", Float) = 0
        _StainColor ("독 색", Color) = (0.416, 0.118, 0.651, 1)
        _StainEdgeColor ("독 가장자리 색", Color) = (0.831, 0.361, 1, 1)
        _StainGlossColor ("젖은 반짝임 색", Color) = (0.91, 0.69, 1, 1)
        _StainOpacity ("독 진하기", Range(0, 1)) = 0.84
        _StainStart ("덮는 양 (낮을수록 아래까지 덮는다)", Range(0.6, 1)) = 0.76
        _StainEdge ("가장자리 밝기", Range(0, 1)) = 0.45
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
            #pragma shader_feature_local_fragment _STAIN_ON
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
                half4 _StainColor;
                half4 _StainEdgeColor;
                half4 _StainGlossColor;
                half _StainOn;
                half _StainOpacity;
                half _StainStart;
                half _StainEdge;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 stain : TEXCOORD3; // 모델의 넷째 UV 칸(위 설명)
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half3 normalWS : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float3 pattern : TEXCOORD2; // xy = 무늬 좌표, z = 몸 안에서의 화면 높이
                float2 stain : TEXCOORD3;   // x = 옆 위치, y = 높이(0 ~ 1)
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.pattern = StatusPattern(input.positionOS.xyz, output.positionWS);
                output.stain = input.stain;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half3 viewDir = GetWorldSpaceNormalizeViewDir(input.positionWS);
                // 0 = 카메라를 똑바로 보는 면, 1 = 옆으로 비껴 보이는 면(몸 윤곽)
                half edge = 1.0h - saturate(dot(normalize(input.normalWS), viewDir));

            #if defined(_STAIN_ON)
                // 독이 덮는 정도 = 높이 + 세로로 길게 늘인 무늬(줄기) + 잔무늬. 높을수록 크고, _StainStart를 넘는 곳만 덮인다.
                // 줄기 무늬를 시간에 따라 위쪽에서 읽어 와서, 독이 아래로 천천히 흘러내리는 것처럼 보인다.
                half streak = SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, float2(input.stain.x * 1.09, input.stain.y * 0.175 + frac(_Time.y * 0.05))).r;
                half detail = SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, input.stain * 1.26).r;
                half amount = 0.45h * streak + 0.12h * detail + 0.55h * (half)input.stain.y;
                half wet = smoothstep(_StainStart - 0.05h, _StainStart + 0.07h, amount);
                half border = pow(saturate(1.0h - abs(amount - _StainStart) * 20.0h) + 0.0001h, 1.4h) * _StainEdge
                    * (0.5h + 0.16h * (half)sin(_Time.y * TWO_PI));
                half cover = wet * _StainOpacity;
                half light = 1.2h - 0.95h * edge; // 카메라를 보는 면이 밝고 비스듬한 면이 어두워 두께가 느껴진다
                half3 poison = lerp(_StainColor.rgb * (light * cover), _StainEdgeColor.rgb, border);
                poison += _StainGlossColor.rgb * (wet * saturate(light - 0.8h) * 0.8h);
                return half4(poison, (1.0h - cover) * (1.0h - border));
            #else
                half rim = pow(saturate((edge - _RimStart) / (1.0h - _RimStart)) + 0.0001h, _RimPower) * _RimStrength;
                rim *= 1.0h - _Pulse + _Pulse * sin(_Time.y * TWO_PI);
                rim *= lerp(1.0h, StatusEmber(input.pattern.xy), _RimBreak);
                half3 rimColor = lerp(_RimColorA.rgb, _RimColorB.rgb, StatusFlow(input.pattern.z));

                // 그을음: 세기가 1에 가까울수록 원래 밝기의 _CharDark배까지 어두워진다
                half noise = SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, input.pattern.xy).r;
                half keep = lerp(1.0h, _CharDark, saturate(_CharBase + _CharNoise * noise));

                return half4(rimColor * rim, keep * (1.0h - rim));
            #endif
            }
            ENDHLSL
        }
    }
    Fallback Off
}
