# Muse work 브랜치 실기기 2대 전투 동기화 테스트 보고서 (2026-12-28)

## 환경

- 브랜치: `work`, 코드 기준 커밋 `834644c5` (보고서 커밋 `5b52843c` 포함 HEAD에서 빌드)
- Unity: 6000.3.5f2, Android 릴리스(IL2CPP, arm64), Development Build 아님
- APK: `hexiege-work-2002.apk`, 152,983,497바이트, versionCode 2002 / versionName 0.1.0
- APK SHA-256: `D82E8649A700B98F3D8E1B98E5AB0FFE1C09EA9A0633E67D4CA3DB4D61C180AF`
- 서명: 새 업로드 키와 일치. SHA-1 `9C:19:FB:A8:B7:FE:5E:84:2B:1A:CD:4F:51:58:DE:F5:3B:3F:D6:5A`, SHA-256 `5E:42:B0:2E:06:4C:DA:67:97:70:EC:DA:53:6B:7F:41:1A:D1:F2:19:2D:C0:16:2F:92:10:1A:CF:17:64:39:98`
- versionCode 2002와 서명 설정은 로컬 ProjectSettings 변경이며 커밋하지 않았다.
- 기기 A: SM-N971N, Android 12. 기기 B: SM-S901N, Android 16. 두 기기 모두 `adb install -r` 성공, 데이터 유지, 설치 후 versionCode 2002 확인.
- 전용 커스텀 방만 사용, 공개 매치메이킹 미사용. 초대 코드는 보고서에서 생략.
- 기본 전투 모드(ResultPresentation, 값 2)로 추정되는 기본 설정 경기만 수행. 모드 변경은 씬 필드 변경 후 재빌드가 필요해 이번 서명 빌드에서는 수행하지 않았다.

## 경기 1 (B=Host, A=Client)

- PASS: 로비, 방 생성, 코드 참가, Relay/DTLS/Netcode 연결, Game 씬 진입. 이전 Codex 환경의 "Failed to establish connection with the Relay server."는 재현되지 않았다.
- PASS: 맵 전송 해시 일치. Host/Client 모두 `MapTransferSucceeded`, HashMatch=True, MapType=ThreeLane, 해시 `b4e8cc74de1844b5`, ResendCount=0.
- PASS: 양쪽 TrainingCamp 건설, 기본 유닛 3기씩 생산, 자동 진군, 영토 확장. 양쪽 화면 모두 영토 41/41로 일치.
- PASS: Host 유닛과 Client 유닛이 각각 상대 성을 공격해 양쪽 성 HP가 감소하는 것을 양쪽 화면에서 관찰. 종료 시점 상대 성 HP 11104가 양쪽 화면에서 동일하게 표시.
- PASS: Host(B) 게임 포기 후 A 승리, B 패배로 양쪽 결과 일치, 로비 복귀 버튼 표시.

## 경기 2 (역할 교대, A=Host, B=Client)

- PASS: 방 생성·참가·Relay 연결·Game 씬 진입 재현.
- PASS: 맵 전송 해시 일치. 양쪽 `MapTransferSucceeded`, HashMatch=True, MapType=ObstacleOpen, 해시 `7ff9cdf907e8ee3e`, ResendCount=0.
- PASS: 양쪽 TrainingCamp 건설과 유닛 생산·진군·영토 확장. 양쪽 화면 모두 영토 41/40으로 일치, 상대 성 공격과 HP 표시 관찰.

## 미검증 (PASS로 처리하지 않음)

- DeterministicTimedScheduler(값 3) 경기와 `[TIMED-QUEUE]` enqueue/dispatch 대조: 씬 필드 변경 후 재빌드 필요, 미수행.
- 대표 3종(RhinoBreaker 1.05초, LittleKnight 0.25/1.15초, Tank 투사체) 분리 재현과 HP·시점 정밀 대조: 릴리스 빌드 logcat에 전투 진단 로그가 없어 회차·타격 번호 대조 불가, 미검증.
- 전체 25종 공격 경로별 확인, 혼합 치명타·scope 사전 취소, 동일 ID 교체 fixture: 미수행.
- Legacy 모드 복귀 경기: 미수행.
- 움직임 모드·스키마·프로필 해시: 릴리스 로그에서 확인 불가.

## 문제점

- 릴리스 빌드 logcat에는 맵 전송 로그 외 전투 진단 로그가 남지 않아, 실기기 전투의 정밀 대조는 개발 빌드 또는 진단 로그 활성화 빌드가 필요하다.
- 경기 중 외부 앱 알림이 화면에 표시될 수 있어 스크린샷 공유 시 주의가 필요하다. 보고서에는 포함하지 않았다.
- 핵심 문서와 StatsReference는 의도적으로 갱신하지 않았다.
