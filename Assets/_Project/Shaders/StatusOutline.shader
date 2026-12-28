// ============================================================================
// StatusOutline.shader
// 상태 이펙트(독 · 힐 · 화상)에 걸린 유닛의 "몸 테두리 선"을 그리는 셰이더.
//
// 무엇을 하나(초급자용 설명):
//   같은 모델을 바깥으로 _Width(미터)만큼 부풀려 뒷면만 그린다(Cull Front). 부푼 모델이 몸 밖으로 나온 부분만 보이므로
//   몸 둘레에 선이 생긴다. StatusBody.shader가 남긴 스텐실 표시(128)가 있는 픽셀, 곧 몸이 보이는 곳에는 그리지 않는다.
//
// 🔴 왜 법선(normal)이 아니라 탄젠트(tangent)로 부풀리나:
//   이 게임의 유닛 모델은 각진 면마다 법선이 따로 있다(같은 자리의 점이 면마다 갈라져 있다). 법선 방향으로 부풀리면
//   면과 면 사이가 벌어져 선이 끊긴다. 그래서 모델을 가져올 때 UnitOutlineNormalImporter(에디터 스크립트)가
//   "같은 자리에 있는 점들의 방향을 하나로 합친 값"을 탄젠트 칸에 넣어 둔다. 유닛 재질은 노멀 맵을 쓰지 않아 탄젠트가 비어 있던 칸이다.
//   ⚠ 유닛 재질에 노멀 맵을 쓰게 되면 이 약속을 다시 정해야 한다.
//
// 화면이 무거우면: UnitEffectConfig의 「Status Outline Enabled」를 끄면 이 재질만 빠지고 몸 위 빛 · 그을음 · 파티클은 남는다.
// URP 전용. 그림자 · 깊이 패스가 없다.
// ============================================================================
Shader "Hexiege/VFX/StatusOutline"
{
    Properties
    {
        _RimColorA ("선 색 A", Color) = (0.6, 0.13, 0.93, 1)
        _RimColorB ("선 색 B (A와 B가 번갈아 흐른다)", Color) = (0.88, 0.49, 1, 1)
        _Width ("선 굵기(월드 미터)", Range(0, 0.05)) = 0.011
        _Opacity ("선 진하기", Range(0, 1)) = 0.95
        _LineBreak ("잔불처럼 끊기 (0 = 이어짐, 1 = 끊어짐)", Range(0, 1)) = 0
        [NoScaleOffset] _NoiseTex ("무늬(회색)", 2D) = "gray" {}
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-9" "RenderType" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            Name "StatusOutline"
            Tags { "LightMode" = "UniversalForward" }

            Blend SrcAlpha OneMinusSrcAlpha, Zero One
            ZWrite Off
            ZTest LEqual
            Cull Front
            Stencil { Ref 128 ReadMask 128 Comp NotEqual }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 2.0
            #include "StatusBodyCommon.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _RimColorA;
                half4 _RimColorB;
                float _Width;
                half _Opacity;
                half _LineBreak;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float4 tangentOS : TANGENT; // xyz = 합친 바깥 방향(위 설명)
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 pattern : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                positionWS += TransformObjectToWorldDir(input.tangentOS.xyz) * _Width;
                output.positionCS = TransformWorldToHClip(positionWS);
                output.pattern = StatusPattern(input.positionOS.xyz, positionWS);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half ember = StatusEmber(input.pattern.xy);
                half mixAB = lerp(StatusFlow(input.pattern.z), ember, _LineBreak);
                half alpha = _Opacity * lerp(1.0h, 0.35h + 0.65h * ember, _LineBreak);
                return half4(lerp(_RimColorA.rgb, _RimColorB.rgb, mixAB), alpha);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
