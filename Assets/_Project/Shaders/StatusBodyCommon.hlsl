// ============================================================================
// StatusBodyCommon.hlsl
// StatusBody.shader와 StatusOutline.shader가 함께 쓰는 계산(무늬 좌표 · 색 흐름 · 잔불 무늬).
// 두 셰이더가 같은 식을 써야 몸 위의 빛과 테두리 선이 한 덩어리처럼 움직인다.
// ============================================================================
#ifndef HEXIEGE_STATUS_BODY_COMMON_INCLUDED
#define HEXIEGE_STATUS_BODY_COMMON_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

TEXTURE2D(_NoiseTex);
SAMPLER(sampler_NoiseTex);

// 무늬 좌표를 만든다.
//   x : 모델에 붙은 좌표(월드 미터 크기). 유닛이 걷거나 돌아도 무늬가 몸에서 미끄러지지 않는다.
//       모델마다 어느 축이 위인지 달라서 세 축을 모두 섞는다.
//   y : 유닛 원점에서 잰 실제 높이(미터). 잔불이 위로 올라가게 하는 데 쓴다.
//   z : 유닛 원점에서 잰 화면 위아래 위치(미터). 색이 화면 위쪽으로 흐르게 하는 데 쓴다.
float3 StatusPattern(float3 positionOS, float3 positionWS)
{
    float4x4 objectToWorld = GetObjectToWorldMatrix();
    float scale = length(float3(objectToWorld._m00, objectToWorld._m10, objectToWorld._m20));
    float3 local = positionOS * scale;
    float3 fromOrigin = positionWS - float3(objectToWorld._m03, objectToWorld._m13, objectToWorld._m23);
    return float3(local.x + (local.y + local.z) * 0.6, fromOrigin.y, dot(fromOrigin, UNITY_MATRIX_V[1].xyz));
}

// 두 색이 약 0.29m 간격으로 번갈아 위로 흐른다(0 ~ 1).
half StatusFlow(float height)
{
    return 0.5h + 0.5h * (half)sin(height * 22.0 - _Time.y * TWO_PI);
}

// 끊어졌다 이어지는 잔불 무늬(0 = 꺼짐, 1 = 타는 중). 무늬가 천천히 위로 올라간다.
half StatusEmber(float2 pattern)
{
    half noise = SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, pattern * 1.7 - float2(0.0, frac(_Time.y * 0.31))).r;
    return saturate((noise - 0.42h) / 0.3h);
}

#endif
