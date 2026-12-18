// ============================================================================
// UgsRequestFailure.cs
// UGS SDK 가 던진 예외가 "인터넷 문제(서버에 닿지 못함 · 응답 시간 초과)" 때문인지 판정하는
// 상태 없는 정적 함수 하나를 둔다.
//
// 이 파일이 필요한 이유 (초급 개발자용 설명):
//   같은 판정이 두 곳에서 필요하다.
//     ① 로그인 — UGS 연결 실패 안내(UgsAuthenticationService.IsNetworkFailure, 2026-12-17)
//     ② 닉네임 저장 — Cloud Save 저장 실패 안내(PlayerProfileService.IsNetworkFailure, 2026-12-18)
//   두 곳이 각자 판정 줄을 가지면 한쪽만 고쳐지는 일이 생기므로, 판정 기준을 이 한 곳에 둔다.
//   SDK 예외 형식(RequestFailedException · CommonErrorCodes)은 Infrastructure 안에만 둔다
//   — Application 레이어는 각 서비스 인터페이스의 bool 결과만 본다.
//
// 로그를 남기지 않고 예외를 잡거나 바꾸지도 않는다(판정만 한다).
// Task: Assets/_Project/Docs/_Tasks/2026-12-18/09_14_code-only-followups/Plan.md 2-2.
// Infrastructure 레이어.
// ============================================================================

using System;
using Unity.Services.Core;

namespace Hexiege.Infrastructure
{
    /// <summary>
    /// UGS 요청 실패 예외의 원인을 판정하는 정적 도우미.
    /// </summary>
    public static class UgsRequestFailure
    {
        /// <summary>
        /// 예외(또는 그 안쪽 예외)가 UGS 요청의 인터넷 원인 실패이면 true.
        /// </summary>
        /// <param name="error">SDK 호출이 던진 예외. null 이면 false.</param>
        public static bool IsNetwork(Exception error)
        {
            // UGS SDK 는 요청 실패를 RequestFailedException 으로 던지고,
            // 연결 자체가 안 된 경우와 시간 초과를 공통 오류 코드로 구분한다.
            //   TransportError = 서버에 닿지 못함(인터넷 끊김 · DNS 실패 등), Timeout = 응답 시간 초과.
            // 비동기 호출이 예외를 감싸서 올려 보낼 수 있으므로 안쪽 예외까지 따라가며 본다.
            // ⚠️ 실기 확인 전: 인터넷을 끊었을 때 실제로 이 두 코드가 오는지,
            //    그리고 Cloud Save 예외가 RequestFailedException 을 물려받는지는 확인되지 않았다.
            //    로그인은 [LOGIN-OFFLINE] BridgeFailed 의 Cause, 닉네임 저장은 [NICKNAME-SAVE] Failed 의 Cause 로 확인한다.
            for (Exception e = error; e != null; e = e.InnerException)
            {
                if (e is RequestFailedException requestFailed &&
                    (requestFailed.ErrorCode == CommonErrorCodes.TransportError ||
                     requestFailed.ErrorCode == CommonErrorCodes.Timeout))
                {
                    return true;
                }
            }
            return false;
        }
    }
}
