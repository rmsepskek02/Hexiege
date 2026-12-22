# Muse work 브랜치 테스트 보고서 (코덱스 전달용)

지시문: `Assets/_Project/Docs/_Tasks/2026-12-19/12_28_combat-sync-integration/MuseTest.md`
대상 work `af00d5409f75757023630756f166c187964b3bb4` (Add opt-in deterministic timed combat scheduling)

## 환경
- goro PC, Unity 6000.3.5f2, worktree `D:\Projects\Hexiege\Hexiege-qa-1221`, branch work, HEAD af00d540
- 실행: Unity 배치 모드 `Hexiege.Editor.Combat.RunUnitActionSelfValidation.Run`, 2026-12-22 05:12 KST 시작
- 로그: `D:\Projects\Hexiege\work-regression-20261222.log` (301,811,075바이트, 마지막 기록 11:45 KST)
- 겹친 작업: 같은 PC GUI Unity 에디터 MPPM 클론이 사전 실행 중이었다.

## 결과 (배치 회귀)
- PASS: `[UAS-DIAG] Deterministic timed scheduler PASS: negotiation, shared FIFO, frame barrier and teardown.`
- PASS: `[UAS-DIAG] Next-match Legacy rollback PASS: in-match switch rejected, teardown clears contract, next match accepts Legacy.`
- PASS: Inferno native burn scope, BloomFairy timeline, UAS-AUTH-PRESENT, UAS-DIAG self-validation(25-type attack manifest 포함), PRODUCTION-TIMELINE, C2-AUTHORITY, C3-PRESENTATION-SHADOW
- PASS: PROJECTILE-END verdict=PASS (server/server-tower/server-charge)
- 로그 마지막 구간에서 FAIL, error CS, TIMED-QUEUE 줄이 확인되지 않았다.
- 주의: 검증 PASS 줄은 05:24 KST에 기록됐으나 Unity 프로세스는 이후 ADB 스캔 로그만 남기며 11:45 KST까지 종료되지 않았고 Exiting batchmode 없이 프로세스가 사라졌다. 배치 종료가 정상 완료됐는지는 미확인이다. 검증 자체의 PASS와 프로세스 종료 이상은 분리해서 봐야 한다.

## 미검증 (GUI 두 클라이언트 실기)
SSH 무화면이라 아래는 실행 불가, 미검증으로 남긴다.
- ResultPresentation(값 2) 경기와 DeterministicTimedScheduler(값 3) 경기, PresentationShadow(값 1)
- Host/Client 역할 교대, RhinoBreaker 타격 1.05초, LittleKnight 연속 0.25초·1.15초, Tank 발사 후 0.1667초 분리 확인
- [TIMED-QUEUE] enqueue/dispatch 로그 대조, scope 포함/없는 치명타 혼합, 대상 교체 fixture
- 전체 25종 멀티 실기 경로, 종료 후 새 경기 Legacy 복귀 실기 확인
- Codex 기록대로 Relay DTLS 연결 실패로 Game 씬 도달이 선행 과제다.

## 발견 문제
- Python 경로: `HEXIEGE_PYTHON` 환경변수 우선으로 바뀌었으나 폴백은 여전히 `~/.cache/codex-runtimes/codex-primary-runtime/dependencies/python/python.exe` 하드코딩이다. PATH 탐색이 근본 수정이다.
- 배치 프로세스 종료 이상: 검증 완료 후에도 Unity가 수 시간 종료되지 않았다. MPPM 클론/ADB 스캔과의 관계 가능성을 기록하고 원인 확정은 하지 않는다.

main 병합은 하지 않았다. 핵심 문서도 갱신하지 않았다.

---
인코딩 복원 기록 (2026-12-22): 원본 파일의 한글 일부가 깨져 UTF-8로 읽히지 않아, 내용과 수치는 그대로 두고 UTF-8로 다시 저장했다. 복원이 불가능한 일부 글자는 문맥으로 재구성했다.
