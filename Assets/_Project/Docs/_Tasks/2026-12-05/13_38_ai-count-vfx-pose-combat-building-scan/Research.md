# AI 병력 집계·VFX 자세 기록·건물 탐색 — 조사

AI가 양쪽 병력을 비교할 때 같은 유닛 목록을 한 번만 읽도록 하고, VFX가 유닛을 따라가기 전에 화면 자세를 맞출 때 이미 정확한 자세면 같은 값을 다시 쓰지 않도록 한다. 전투 중 건물 탐색은 먼저 반복량과 선택 규칙을 확인한다.

## 확인한 구현

| 항목 | 조사 당시 경로 | 반복 비용과 변경 경계 |
|---|---|---|
| AI 병력 집계 | [AIOpponentController](../../../../Scripts/Application/Services/AIOpponentController.cs) `TryReactionR1 → CountUnits` | 살아 있는 Red/Blue 유닛을 각자 세기 위해 목록 전체를 두 번 방문한다. R1 판단 한 번에서 목록이 N개라면 기존 방문은 2N번이다. |
| 시각 자세 기록 | [VisualRootProjector](../../../../Scripts/Presentation/Unit/VisualRootProjector.cs) `ProjectNow` | LateUpdate와 여러 표현 소비자가 필요할 때 호출하며, 변경 전에는 호출마다 같은 자세도 다시 썼다. 특히 [상태 피해](../../../../Scripts/Presentation/Effects/TimedDamageEffectPresenter.cs)·[버프](../../../../Scripts/Presentation/Effects/UnitBuffVfxPresenter.cs)는 화면이 반전된 클라이언트의 자세를 읽기 바로 전에 투영을 요청한다. 다른 소비자도 있으므로 기존 호출 위치를 보존하고, 실제 Transform의 자세가 이미 맞았을 때만 대입을 건너뛸 수 있다. |
| 전투 건물 탐색 | [UnitCombatUseCase](../../../../Scripts/Application/UseCases/UnitCombatUseCase.cs) 적 후보 탐색 | 월드 감지·공격 및 타일 폴백에서 건물 목록을 읽는 경로를 확인했다. 월드 좌표 제공자가 없거나 값을 못 찾으면 타일 좌표를 사용하며, 범위와 기존 방문 순서에 따라 결과가 달라질 수 있다. 실제 호출 빈도와 지배 비용은 미확인이다. |

## 확인 범위

AI에서는 방문 수, VFX에서는 호출 중 실제 좌표 쓰기 수를 같은 입력에서 비교한다. 실제 Android 경기의 CPU·FPS·발열은 미측정이다.

## 구현·조사 범위 확정

- AI의 R1 집계는 한 번 순회로 통합했다. 시각 자세는 모든 역할에서 Simulation Root의 위치·회전을 한 번에 읽으며, 반전 Client에 한해 실제 VisualRoot와 목표 자세의 성분이 정확히 일치할 때만 대입을 건너뛴다. 호출 위치와 순서, 그 외 역할의 대입은 유지했다.
- 전투 건물 후보를 기존 순서대로 팀별로 관리하면 같은 팀 항목 방문은 줄일 수 있지만, 생존한 적 건물의 실제 월드 위치 조회는 그대로 필요하다. 위치 제공자와 타일 폴백 및 동률·첫 일치 순서 계약이 있고, 건물 목록의 등록·삭제·초기화 변경 지점 7곳과 맞춰 유지해야 한다. 순이득을 뒷받침하는 실측이 없어 건물 탐색 구현은 보존했다.
- 현재 상태는 구현 및 이번 검증 범위 완료다. 2026-12-11 사용자 확인에서 눈에 띄는 VFX 이상이 없었고, 반전 Editor Client의 화상·독 재생과 반환은 로그에서 관측했다. Unity Transform API 시간은 미측정이며, 싱글 AI R1 발동 판정은 추후 시나리오를 조정해 다시 확인한다. 세부 증거는 [Plan](Plan.md#2026-12-11-경기-검증과-완료-범위)에 기록했다.
