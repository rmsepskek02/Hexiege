---
name: gameplay-systems
description: 랠리포인트, 생산 시스템, 건물 배치 등 게임플레이 시스템 세부사항
type: project
---

# 게임플레이 시스템

## 랠리포인트 마커 (2026-03-07)
- GameConfig.RallyMarkerOffset (Vector3, default: 0.05/0.15/0) — **에셋 실제값 0.1/0.28/0**
- GameConfig.RallyMarkerEuler (Vector3, default: 0/0/0) — **에셋 실제값 -90/180/0**
- ProductionTicker.CreateOrMoveMarker(): _config 참조

## Rally lifecycle and moving-construction recovery (current, 2026-10-18)

- User acceptance covers normal single-player and multiplayer behavior after the rally-destination construction correction; the user subsequently visually accepted the AI mine/flag item in single-player on 2026-10-18. This does not close complete-route obstruction rule 45 or prove the historical TerminalContact diagnosis for every unit. Exact implementation, execution evidence and acceptance: `Assets/_Project/Docs/_Tasks/2026-10-13/10_37_rally-point-fix/{Research,Plan}.md`.
- Production and semantic-goal repaths share `UnitMovementUseCase.RequestRallyPath`: retain the original rally coordinate separately from the actual walkable endpoint; use the first reachable ring and shortest route within it. Recovery-prefix/rejoin candidate queries remain ordinary path requests.
- Keep `PathFound`, `CurrentTileSelected`, `NoReachableCandidate` and `ProviderFailure` distinct. Candidate exhaustion is an explicit rally-skip policy; provider failure and ordinary Blocked are never successful arrival. Current-tile selection during movement uses the existing typed singleton only when authoritative tile and actual Root tile agree, then converges to its center.
- `UnitView.MoveToRally` owns the rally context until normal `MoveTo` or cleanup. Commit endpoint changes with the accepted path at the safe coroutine boundary, preserve the same navigation guard and environment revision, and discard stale pending rally paths on environment changes.
- Consume the skip reservation before final NoIntent publication; verify actual accepted closure before invoking the one-shot rally-to-castle callback. Never stop the owning coroutine or invoke its callback from the path query, and never fabricate a same-tile path to bypass Root validation.
- Current input/server validation uses `CanSetRallyPointAt`; markers use per-barracks hide timers and the local-team filter also runs in single-player (Blue player/Red AI). The AI single-player visual report is user acceptance, not measured proof across all devices. User-authorized post-test cleanup removes the disabled rally implementation and its unreferenced ring helpers; retained active syntax and scoped compile/CLR checks are documented in the existing Task.

## 랠리포인트 시스템 구조 맵 (2026-08-08 코드 조사)
> Historical investigation snapshot, preserved. The current rally lifecycle above supersedes its coordinate-validation, shared-timer and single-player-filter descriptions; other recorded observations are not silently revalidated by the focused rally fix.
데이터/이벤트:
- 상태: `Domain/Building/ProductionState.cs:150` `RallyPoint (HexCoord?)`, `BarracksPosition`(get-only, RegisterBarracks 시 확정)
- 이벤트: `Application/Events/GameEvents.cs` `RallyPointChangedEvent(BarracksId, Coord?, Team)` / `UnitProducedEvent(Unit, RallyPoint?, BarracksId)`
- 설정/해제: `UnitProductionUseCase.SetRallyPoint/ClearRallyPoint` (465~488). target==BarracksPosition이면 해제(기획 규칙). state 없으면 **조용히 return**(이벤트 미발행)
- 좌표 유효성 검증 없음 — 맵 밖/비walkable 좌표도 그대로 저장 (서버 RPC에도 검증 없음)

UI/마커(전부 Presentation 로컬):
- 마커 관리 전부 `Presentation/Production/ProductionTicker.cs` (`_rallyMarkers` Dict + **단일** `_autoHideCoroutine`)
- 3초 표시: `ShowMarkerTemporary`/`AutoHideMarker`(WaitForSeconds=timeScale 영향), 팝업 열림 `ShowRallyMarker`, 닫힘 `HideAllRallyMarkers`
- 팝업 연동: `ProductionPanelUI.OnShow → ShowRallyMarker`, `OnBeforeClose → HideAllRallyMarkers`, 조준 진입 `OnRallyPointClick`은 `_popup.Hide()` + **`HideBlockingOverlay()`**(2026-08-08 수정), 완료 `CompleteRallyPointSetting`은 `Close()` 미호출이라 **`HideBlockingOverlay()`로 참조 카운터를 직접 반납**(2026-08-08 추가) 후 `_currentBuilding=null`
- 입력: `InputHandler.HandleClick` 최상단(IsPointerOverUI보다 앞)에서 rally 분기 + `RallyPointSetFrame` 같은프레임 가드
- 파괴/철거 정리: `ProductionTicker.OnBuildingDied → UnregisterBarracks + DestroyMarker`; 철거는 `CancelAllQueue`가 ClearRallyPoint를 먼저 호출
- 업그레이드 승계: `ProductionTicker.OnBuildingUpgraded`가 RallyPoint 저장 → CancelAllQueue → RegisterBarracks → SetRallyPoint 복원 (**서버 가드 없음 → 클라에서도 CancelAllQueue 실행**)

멀티:
- 서버 권위 저장: `NetworkProductionController.SetRallyPointServerRpc`(748~). 결과 ClientRpc 없음 → 클라는 `_production.SetRallyPoint` 로컬 낙관 적용(마커 표시 목적)
- 생산 유닛의 랠리는 `SpawnUnitClientRpc(hasRally/rallyQ/rallyR)`로 서버 값 전달
- 팀 필터: `ProductionTicker.OnRallyPointChanged` 진입부에서 `IsNetworkActive`일 때만 `IsNetworkServer?Blue:Red` 비교 → **싱글플레이(=AI Red)에서는 필터 자체가 비활성**

구조적 취약점(코드 근거 확인, 실기 미검증):
1. `_autoHideCoroutine`이 배럭 단위가 아닌 **단일 필드** → 3초 내 두 번째 ShowMarkerTemporary/ShowRallyMarker가 앞 코루틴을 StopCoroutine → 앞 마커가 영구 표시 잔존. AI가 `SetRallyToMine`으로 모든 배럭을 한 프레임에 설정하므로 N-1개 잔존
2. 싱글플레이 팀 필터 부재 → AI(Red) 깃발이 플레이어 화면에 표시(기획 규칙 1 위반)
3. ~~랠리 조준 중 UIManager 공유 BlockingOverlay(Popup 모드, onTap=Close)를 숨기지 않음~~ → **✅ 2026-08-08 수정 완료·실기 PASS(커밋 `9a19cd5`)**. 스킬 패널(`BuildingSkillPanelUI.cs:328`)과 동일 패턴으로 `OnRallyPointClick`에 `HideBlockingOverlay()` 추가 + `Close()`를 안 거치는 `CompleteRallyPointSetting`에 참조 카운터 반납 1줄 추가. task `_Tasks/2026-08-08/13_33_rally-point-blocking-overlay-bug/`
4. `LoadMap()` 재호출(재경기)마다 `ProductionTicker.Initialize→SubscribeEvents`가 **중복 구독**(`AddTo(this)`는 컴포넌트 파괴 시에만 해제). `_rallyMarkers`도 초기화되지 않고 `BuildingPlacementUseCase.Clear()`는 OnBuildingDied를 발행하지 않아 마커 GameObject 누수

## 공격 방향 — 상세: [attack-direction-refactor.md](attack-direction-refactor.md)
- TryAttack 반환: `(int id, bool isUnit)?` 튜플
- UnitView.CalculateAttackAngle: 실제 transform.position → Atan2 → _meshYOffset 보정
- BuildingFactory.GetBuildingObject(int buildingId) 추가

<a id="mistshrine-mist-tick-boundary--11-heals-open-2026-11-25"></a>
<a id="mistshrine-mist-tick-count--fixed-2026-11-25"></a>
## MistShrine mist tick count — 11 (and 9) heals FIXED (2026-11-25)

*(2026-11-25 updated — heading was "MistShrine mist tick boundary — 11 heals OPEN"; the old anchor id is kept above because `.claude/MEMORY.md` and older links use it.)*

- **Fix as built (`_Tasks/2026-11-25/01_19_mistshrine-heal-tick-cap/` Plan §11 · §12, user test PASS):** all in `MistShrineUseCase.cs`, no RPC / schema change.
  - **Cap** (`bb2088e`): `_healTickCap = FloorToInt(duration / HealTickInterval + 1e-4)` (now 10), per-mist decision counter `HealTickCount` (separate from the dev-only `DiagTicks`, so it works in release). In `TickMists` the 1 s is **subtracted first** (shared phase / `TickAccum` invariant kept), then a capped mist does not fire (`FiredThisTick = false`, no text accumulation). In `ApplyHealTick` ownership, a mist that is **capped AND did not fire this frame** is skipped (`HealTickCount >= _healTickCap && !FiredThisTick`) — not `Remaining <= 0`, which would drop the 10th heal of a phase-0 mist.
  - **Fire tolerance** (`efc261a`): fire when `TickAccum >= 1 − HealTickFireTolerance` (1e-4 s). Without it a lone phase-0 mist at fixed 1/60 s reached the expiry frame with `TickAccum = 0.99999756` / `Remaining = −0.0000195` → **9 heals** (simulation ~1 in 2000 jittered-60 fps runs; never seen on device). The tolerance only moves a fire earlier; any extra fire is caught by the cap. The old comparison is kept as a one-line comment (`// 수정 전 줄(비교용 보존)`).
  - Cap and tolerance are a pair: cap = never more than duration ÷ 1 s, tolerance = never fewer for a mist that lasts its full duration. Rule: Buildings 「MistShrine 물안개 힐 시스템」 rule 6 (count clause added 2026-11-25).
- **Diagnostics now `DiagRev=4`** in all four `[MIST-DIAG]` files (UseCase · `NetworkMistShrineController` · `NetworkHealthSync` · `MistShrinePanelUI`) — the four files bump together *(2026-12-10 — was `DiagRev=2`; the panel added `PanelShow` (`UseIcon` · `UseIconEnabled` · `BorderShared` · `BorderInset` · `BorderRadius`) and all lines were aligned to 4; 3 was used once by `PanelShow` alone and is skipped; a log with `PanelShow` 3/4 but other lines 2 is a pre-alignment build — `_Tasks/2026-12-10/08_49_mist-shrine-icon/` Plan §16)*. Since rev 2: `MistEnded` adds `TickCap` · `TickCapBlocked` (blocked fires are not counted in `Ticks`; `Ticks + TickCapBlocked` = pre-fix count). Still `개발`.
- **Regression:** `Assets/Editor/Tools/Combat/RunUnitActionSelfValidation.MistShrineTickCap.cs` MT-1 (cap value) · MT-2 (10 heals at 0.1 s and 1/60 s × phase 0 / 0.5 / 0.923 / 0.99) · MT-2b (former 9-heal case) · MT-3 (observed 0.923 / 0.112 s case blocked once) · MT-4 (capped mist hands an overlapped target to the other mist) · MT-5 (phase invariant). Suite PASS reported by the user.
- **Device result (one multiplayer match, Editor Host · Android Client, build `efc261a`):** 18 `Reason=Expire` mists all `Ticks=10`, one `TickCapBlocked=1`; destroyed-shrine / game-end mists stop early (6 / 5 ticks) as expected.
- *Original defect record (cause analysis, 2026-11-25 before the fix) — kept below:*
- **Defect (multiplayer log, 1 of 31 mists):** a mist of duration 10 s healed 11 times (`Ticks=11`, `PhaseMs=923`, `FirstTickMs=100`, `SumDtMs=10080`) → 110 instead of 100 per target.
- **Cause (code, re-read 2026-11-25):** `Assets/_Project/Scripts/Application/UseCases/MistShrineUseCase.cs` `TickMists` does (1) `Remaining -= dt; TickAccum += dt;` and fires when `TickAccum >= 1`, (2) `ApplyHealTick()`, then (3) removes mists with `Remaining <= 0`. Phase alignment (Buildings 「MistShrine 물안개 힐 시스템」 rule 8-1-a — do NOT revert it) can put the first tick right after start, so the 11th falls at ~10.08 s; in a ~0.1 s server frame the fire step wins over the expiry step.
- **Design intent confirmed by the user (2026-11-25):** one mist = heal every 1 s, **10 ticks total** (「…초당 1회 10포 지속 총 10회 발생으로 알맞게 적용되도록 수정하는게 맞는거같다…」). Fixed 2026-11-25 — see the fix bullets above *(2026-11-25 updated — was "Fix is the next task (new Task docs first) — ROADMAP 「기획·경제·콘텐츠·UI」.")*
- **Diagnostics in place:** `[MIST-DIAG]` (`091d11b`, kept as `개발`) — `MistEnded` carries `Ticks` · `SumDtMs` · `WallMs` · `BuildingHeals` · `DupTargetHeals`; use per-mist `Ticks` to verify the fix. Lines: `Diag=MistShrine, DiagRev=4` *(2026-12-10 updated — was `DiagRev=2`, see the bullet above; 2026-11-25 — was `DiagRev=1`, bumped by the tick-cap fix)*. Source of the verdict: `_Tasks/2026-11-24/11_28_mistshrine-multi-diag/Plan.md` §6.
- Not a defect: the Client cooldown mirror keeps ticking after the shrine dies (one extra `CooldownExpired` line) — display timer only.

## MistShrine 물안개 힐 — 에디터 셋업 진입점 (2026-08-21 복구)

> 2026-08-17 `675203ae` 로 `MEMORY.md` 「주요 파일 위치」 표에서 소실.
> **셋업 스크립트 경로와 메뉴 순서는 다른 문서에 남아 있지 않은 유일본**이라 여기로 복구한다.
> (`MistShrineUseCase` / `MistShrinePanelUI` / `MistShrineRangeIndicator` 의 런타임 코드 경로는
>  `TechnicalDesignDocument.md` · `WORK_HISTORY.md` 에 있어 중복 복구하지 않는다.)

- 에디터 셋업: `Assets/Editor/Setup/MistShrineSetup_Config.cs` · `MistShrineSetup_Scene.cs`
- **메뉴는 순서대로 실행해야 한다**:
  `Hexiege/MistShrine/1. Apply Config Values` → `2. Setup Scene (Panel, Range, Network)`
- 알려진 기술부채: `ProductionPanelUI` 의 `_unitAutoIndicators`(GameObject) ↔ `_unitBorderOverlays`(Image) 가
  **같은 BorderOverlay 를 이중 배선**한다. 정리는 별도 작업이며, **다른 패널로 복제 금지**(UI 규칙 14).
  **[🔴 2026-10-01 정정 — 원문은 지우지 않는다(B-7).]** 🔴 **그 이중 배선은 이미 제거됐다**
  (`_Tasks/2026-08-13/05_05_production-auto-indicator-dedup/`). 지금은 `CanvasGroup` 알파 단일
  경로만 남아 있고, GameObject 쪽 목록 필드는 **`.cs` 전체와 세 씬에서 0건**이다(2026-10-01 실측).
  「다른 패널로 복제 금지」는 그대로 유효하다 — 복제할 원본 자체가 없어진 것이다.

## Human cannon front arc + tower range display (2026-11-09~10, `_Tasks/2026-11-09/22_19_cannon-tower-front-arc/` Plan §12)
- **Single source** `Scripts/Application/Combat/TowerFrontArc.cs` (static, Application): `AppliesTo(type, race)` = AutoTower + Human only; `ResolveDomainForward(team)` Blue +Z / Red −Z (same sign rule as `ProjectileSettings.ResolveTowerMuzzle`, which was left untouched); `IsInFrontArc` uses the XZ dot ≥ `MinFrontDot` = 0.5 − 0.001. The tolerance is required: with `TileHeight` 0.866 (not √3/2) the FlatTop diagonal-front neighbour is **60.0007°** (dot 0.499989) and a strict `≥ 0.5` drops the whole diagonal. Overlap (XZ dist² < 1e-6) counts as in-arc.
- Judgment: `TowerCombatUseCase.FindNearestEnemyUnit` — range check → (Human) arc check → nearest. Only **provider (Transform = view) positions** are normalised to domain; the `HexToWorld` fallback already is domain. Out-of-arc only → null → existing flow: no fire, cooldown keeps ticking, no recharge. C-6 source-gate lines, `ExecuteTowerAttack` signature and the 5-arg constructor were kept on purpose (Editor fixtures/reflection).
- Range display shares the judgment source: range conversion moved into `TryResolveAttackRangeWorld`, read-only `GetTowerRangeDisplay` for the panel (safe on Client — only `Tick` is server-only). `BuildingActionPanelUI` gets it through `SetTowerRangeSource(() => _towerCombat)` in `GameBootstrapper.Setup` (lambda reads the current UseCase after map reloads; no `IGameServices` change). Forward on screen = `ToView(center + forward) − ToView(center)` so the Red screen still points up.
- `TowerRangeIndicator` is **runtime-created** (no scene/prefab): code meshes with vertex colours on a **copy** of Resources `NoBuildHatch.mat` (SkillAimOverlay decal shader, ZTest LEqual — never Always), Y 0.06 (tile top 0.05 is opaque). User's final look: cannon = red 120° sector only, 360° towers = red ring only, no grey/white base ring — fill (235,45,35,64), edge (255,70,55,220).
- Hide on **every** close path via `OnBeforeClose` with a pending reason (PanelClosed · Demolish · TowerDied · GameEnd · GameStart · NotTower · Retarget · NoRange). Only own living buildings open the panel (`InputHandler` pre-check), so enemy ranges never show.
- Diagnostics (`개발`): `[TOWER-ARC]` Fire/HoldBegin/HoldEnd/End (server only; End from one `OnGameEnd` subscription in `GameBootstrapper` — block-body lambda so `[Conditional]` is stripped in release), `[TOWER-RANGE]` Show/Hide (both peers; `JudgeRange` vs `DisplayRadius`, `ScreenForward`). Regression: ARC-a~f, ARC-R3 (flipped mapper), C-2 Red unit moved to (0.6, 0, −2.4).
- Stale comment left: `BuildingActionPanelUI.cs` header 2026-11-09 block still describes the pre-`43b7863` look (ring for all + arc on top).

## 팀별 초상화 동적 업데이트 (2026-03-14)
- ProductionPanelUI: UpdateButtonPortraits(TeamId) — Show(barracks) 시 교체
- BuildingPlacementUI: UpdateButtonPortraits(TeamId) — Show(coord, team) 시 교체
