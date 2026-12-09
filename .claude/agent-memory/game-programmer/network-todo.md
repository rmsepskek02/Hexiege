# 네트워크 미완성 항목 (코드 분석 결과, 2026-02-27)

- BuildFailedClientRpc / EnqueueFailedClientRpc: UI 피드백 미구현 (RPC 구조 완성, 함수 내부에 UI 호출만 추가하면 됨) → UI 기획 후 구현 예정
- ~~ProductionPanelUI 자동생산 롱프레스: 멀티플레이 분기 없음~~ → 완료 (2026-03-07): ToggleAutoServerRpc + AutoProductionChangedClientRpc 정상 구현 확인
- NetworkGameEndController._lobbySceneName: "SampleScene" 하드코딩 → 실제 씬명 매칭 필요
- ~~생산 큐 추가 후 클라이언트 UI 즉시 갱신: SyncQueueStateClientRpc가 EnqueueUnit 이후 호출되나 OnProductionQueueChanged가 서버에서만 발행 → 클라이언트 UI는 ProductionStartedClientRpc까지 대기~~ → 완료 (2026-03-01)

## 인게임 이탈 판정 — 1단계 이후 남은 것 (2026-12-07, 상세 → [network-infra.md](network-infra.md) 「인게임 이탈 판정 1단계」)

- 1단계는 사용자 승인으로 완료 처리됐지만 **정적 QA·시뮬레이션만** 거쳤다 — 3차·BUG-1/2 수정분 Unity 컴파일과 멀티 실기 미실행.
- 2단계: 전적 기록 서버 대조 task(Relay 경로만 끊김 → 양쪽 승리 주장 가리기).
- 별도 task: 「멈출 수 있는 게임 시계」(Unity 시간 + NGO 서버 시계 혼용 해소 → Host 정지 가능). 착수 전 NGO `ServerTime`·`timeScale` 관계 확인.
- 사용자 판단 대기: BUG-3 창(끊김 뒤 1.0~3.0초 성 파괴 = 정상 승패). *(2026-12-08 — 「비활성화 주석 X-1~X-6 최종 삭제」는 X-7 까지 삭제 완료로 닫힘. `ReconnectionHandler` 미사용 코드·`ForceWin` 삭제는 2단계 때 결정.)*
