# Game Programmer — 헥스 그리드 & 좌표/뷰

헥스 좌표계, HexMetrics, ViewConverter, 그리드 렌더링, 카메라.
(좌표계 3D 전환 / 카메라 상세는 [3d-transition.md], [camera-and-view.md] 참조)

---

## 🔴 이 파일이 담는 것 — 색인에서 내려온 상세 목차 (2026-09-29 이동)

> 이 목록은 `MEMORY.md` 「토픽 파일 인덱스」의 **이 파일 항목**에 들어 있던 상세다.
> 색인은 **매 작업마다 읽는 파일**이라 거기에는 한 줄 포인터만 남기고(C-8 · C-11)
> 실측값 · 작업 순서 · 함정 조건을 여기로 내렸다.
> 🔴 **삭제가 아니라 이동이다** — 문장은 그대로 옮겼고, 맨 앞의 자기 파일 링크 한 조각만 덜어냈다
>   (B-6 · E-16 — 폴더 총합 행수가 줄지 않는 것이 이동과 삭제를 가르는 검증법이다).
> ⚠️ 색인의 포인터는 **지우지 않았다** — 링크가 빠진 토픽 파일은 존재하지 않는 파일이 된다(C-10).

- 헥스 좌표계, HexMetrics, ViewConverter, 타일 소유권, 그리드 렌더링, 패스파인딩,
  카메라, URP RT 잔상, **거리 비교는 `HexCoord.Distance`(도메인 정수) 우선**,
  **`HexTile` 상태 계약(`TileKind`/`MineKind`/`HasBuilding` + 계산 프로퍼티 `IsWalkable`) 과
  무작위 맵 1단계 신설 타입** — 타일 상태·건물 배치/철거 작업은 여기부터 읽는다.
  **무작위 맵 2단계 A: 결정적 PRNG `MapRandom`(SplitMix64) · 4스트림 `MapRandomStreams` ·
  seed 파생 순서 · 코드 내장 검증 벡터 · ~~`GameConfig` 테스트 모드 필드 2개~~
  **[🔴 2026-09-15: 그 필드 2개는 삭제됐다 — 토픽 파일에 정정 블록이 있다]** — 맵 생성 작업도 여기부터 읽는다.
  **2단계 H: 격자 11×21 전환 · `MapProjectionUseCase`(설계도 → `HexGrid` 투영) · root seed 생성/보관 ·
  하드코딩 배치 주석 비활성화(`[2단계 대체 대기]`) · I/J/K 미완이 화면에 어떻게 보이는지**
  🔴 **2단계 I: 판정 조건 전환 — `IsWalkable` 은 건설 판정이 아니다.**
  신설 계산 프로퍼티 `AcceptsGeneralBuilding` / `AcceptsMiningPost` / `AcceptsCapture`(setter 없음,
  소유권은 호출부에 남음) · `NoBuild` 만 결과가 달라지는 근거 · 손대면 안 되는 이동 판정 목록 ·
  AI BFS 확장 조건을 좁히면 안 되는 이유 · `GetBuildingAt` vs `HasBuilding` 중복 전수 조사.
  **건설/점령 판정을 만지기 전에 반드시 읽는다.**
  **3단계 C·D(2026-09-09, 동작 무변경): `MapHandoff` 가 맵 계통 어디에 끼는지 ·
  `PrepareAndProjectMap()` → 래퍼 + `PrepareMap()` + `ProjectMap()` 3분할 ·
  🔴 가르면서 반드시 지켜야 하는 3가지(리셋 두 줄·가드는 래퍼에 남긴다 / 인자는
  `MapPreparationResult`) · 임시 고정 seed 는 아직 살아 있다.**
  🔴 **`ProjectMap` 반환형 `void`→`bool`(2026-09-29 2차): 멀티와 공용인 함수를 「한쪽에서만 다르게」
  만드는 가장 값싼 수단은 **반환값**이다(C# 이 반환값 무시를 허용해 멀티 호출부 diff 0줄 ·
  `out` 이나 상태 필드 읽기를 쓰면 안 되는 이유).**
  🔴 **3단계 I(2026-09-14) 정정: 임시 고정 seed 는 주석 비활성화됐고(`CS1587` 주의),
  `CreateRootSeed` 싱글 경로는 `Domain/Map/MapRootSeed.Create()` 로 옮겨졌으며,
  `PrepareAndProjectMap()` 에 멀티 분기(`ProjectHandedOverMap`)가 생겼다 —
  인계가 비면 대체하지 않고 실패 처리한다.**

## 헥스 좌표계 (FlatTop)

- FlatTop 헥스, XZ 평면 (Y는 높이)
- 인접 거리 = 0.866 (= HexMetrics.TileHeight 기반)
- `HexCoord.Distance(a, b)` — 도메인 정수 거리 (월드 거리보다 우선 — ViewConverter 무관, 부동소수점 오차 없음)

### HexCoord 인접 탐색 (표준 패턴)
- `HexMetrics.GetNeighbors`는 부재. `HexGrid.GetNeighbors`는 `List<HexTile>` 반환(순수 좌표 탐색에 부적합)
- 순수 좌표 인접: `HexDirectionExtensions.Count` + `((HexDirection)i).Neighbor(coord)`
- DirectionAngles `{60,120,180,240,300,0}` — 각 방향 실제 Unity 월드 각도. NW(5)=0° (Q=0,R-1 → delta(x:0,z:+1) → atan2(0,1)=0°)

### HexCoord(0,0) 주의
- (0,0)은 일반 타일일 수 있음. `IsInvalid`((0,0) 약속 기반 사설 헬퍼)는 점령 판정에 부적합
- 그리드 경계 검증은 `_grid.HasTile(tile)` 사용
- `default`(미등록) 약속으로 (0,0) 사용 시 기존 관례와 일관성 유지

---

## HexMetrics

- `HexToWorld` / `WorldToHex` — 도메인 좌표 ↔ 월드
- `GridCenter(width, height)` — 맵 중앙. ApplyConfig 이후 호출(준비 완료 후)
- TileHeight — FlatTop 세로 간격, 사거리 계산 기준 (`AttackRange * TileHeight + Epsilon`)

### HexMetrics 초기화 = ApplyConfig 단일 경로 (Phase 2, 2026-06-25)
- `GameBootstrapper.Setup.cs`의 `ApplyConfig(orientation, oc)`가 HexMetrics 설정의 단일 소스: Orientation/HexOrientationContext.Current/TileWidth/TileHeight/**UnitYOffset**
- `StartNetworkGame`(Network.cs): 기존 HexMetrics 수동 설정 4줄 → `ApplyConfig(HexOrientation.FlatTop, oc)` 1줄로 대체. 수동 4줄엔 UnitYOffset이 빠져 있던 부분 중복(partial dup) 해소
- **ApplyConfig는 멱등** — 멀티 경로에서 StartNetworkGame 1회 + LoadMap 내부 1회 = 총 2회 실행되나 같은 값 재대입이라 부작용 없음
- 순서 제약 유지 필수: `ApplyConfig(FlatTop) → GridCenter → ViewConverter.Setup → LoadMap`. ViewConverter 사전 설정은 HexMetrics가 FlatTop 준비된 뒤·LoadMap 전에 와야 함
- 싱글 경로(Map.cs ViewConverter 설정)는 미변경. 수동 4줄은 주석 보존 중(별도 지시 시 삭제)

---

## ViewConverter (Red팀 반전)

- Red팀 좌표/방향 반전 (위치만 반전, 회전은 변환 안 함)
- `ViewConverter.Setup(isRed, mapCenter)` — LoadMap() 이전 호출 필수. ApplyConfig 직후 LocalPlayerTeam 기반
- `ViewConverter.Reset()`은 항상 Blue 고정이므로 싱글플레이 Red팀에서 버그 → Setup 사용
- `ViewConverter.IsFlipped` — 로컬 플레이어 팀 판별 (`IsFlipped ? Red : Blue`)
- `FromView` / `ToView` — 뷰↔도메인 변환. 도메인 좌표로 점유/거리 추적, 비교 시점에만 ToView
- 상대 진영 오브젝트 회전: ViewConverter가 회전 변환 안 하므로 Y축 180도 수동 적용

---

## 타일 소유권

- `HexGrid.GetOwner(HexCoord)` — TryGetValue → tile.Owner 또는 Neutral
- `_ownedTileCounts: Dictionary<TeamId, int>` 캐시 — CountTilesOwnedBy O(187)→O(1). SetOwner 시 ±1 갱신
- `TileOwnershipService`(Application/Services): Pull 모델. 매 프레임 유닛 viewPos → FromView → WorldToHex 역산 → `Dictionary<HexCoord, HashSet<TeamId>>`. 한 팀만 있고 GetOwner!=claimingTeam일 때만 SetOwner+OnTileOwnerChanged. HashSet 풀
- 점령 규칙: 한 팀만 있을 때만 갱신, 양 팀 동시면 유지(분쟁지), 비어있으면 유지(영구화)
- 서버 가드: 싱글(`!IsNetworkActive`) + Host(`IsNetworkServer`) 통과, 순수 Client 차단

---

## 그리드 렌더링

- `HexGridRenderer` — 타일/광산 렌더
- 중립 광산: `_goldMineObjects` Dictionary. 초기 숨김(`tile.Owner != Neutral`). HideGoldMine/ShowGoldMine. OnBuildingPlaced→Hide / OnEntityDied(MiningPost)→Show

---

## 패스파인딩

- `HexPathfinder.FindPath()` — goal blocked 체크 제거(목표 타일이 선점돼도 탐색). blocked는 경로 중간 타일만, 도착 충돌은 ProcessStep
- CongestionAwarePathfinder — 혼잡도 가중 A* (unit-building.md 참조)
- 근접 유닛 non-walkable 목표(Castle): 경로에 Castle 타일 추가 → Lerp 이동 연장으로 접근

---

## 카메라

- CameraController: 줌 DOTween 보간. `_targetZoom`/`_zoomTween`(Kill 후 새 Tween)/`_zoomDuration`(0.25f). Awake 초기화, OnDestroy Kill
- 카메라 초기 위치는 맵 중앙 유지 (SetCameraStartPositionForTeam 호출 금지)
- ClampPosition은 매 프레임 orthographicSize 읽음

---

## Android URP RenderTexture 잔상 (캐릭터 프리뷰)

- 근본 원인: RT 에셋(m_AntiAliasing:2)과 카메라(allowMSAA=false) sample 불일치 → clear 실패 → 잔상
- 체크리스트: RT m_AntiAliasing:1(YAML 직접 확인), Camera allowMSAA/allowHDR=false, backgroundColor.alpha=1, URP antialiasing=None / renderType=Base / renderShadows=false

---

## HexTile state contract — `TileKind` / `MineKind` / `HasBuilding` (2026-09-02 phase 1)

Random-map work, phase 1 of 3. **Structure change only — no behavior change intended.**
Task docs: `Assets/_Project/Docs/_Tasks/2026-09-01/19_49_random-map-phase1-tilekind/`.
Contract single source: `TechnicalDesignDocument.md` 「`HexTile` 런타임 상태 계약」.

**What `HexTile` looks like now** (`Domain/Hex/HexTile.cs`)

- `TileKind TileKind` (Normal/NoBuild/Blocked) — map definition, static during a match, setter kept for load time
- `MineKind MineKind` (None/Neutral/BlueStart/RedStart) — projected from the mine placement list at load
- `bool HasBuilding` — dynamic, set on place / cleared on remove
- `bool IsWalkable => TileKind != Blocked && MineKind == None && !HasBuilding` — **computed, no setter**
- Constructor is `HexTile(HexCoord, TeamId = Neutral)`; the old `isWalkable` parameter is gone
  (only caller is `HexGrid.Generate()` at `HexGrid.cs:93`, which used the default).

**Where the writes live now** (these are the ONLY writes in the codebase)

- `HasBuilding = true` — `BuildingPlacementUseCase.PlaceBuildingWithId` and `.PlaceBuildingInternal`
  (`PlaceBuilding` / `PlaceMiningPost` / `PlaceMiningPostDirect` all funnel through `PlaceBuildingInternal`)
- `HasBuilding = false` — `BuildingPlacementUseCase.RemoveBuilding` only, **unconditionally**.
  The old `if (!tile.HasGoldMine)` guard is gone on purpose: the computed `IsWalkable` already requires
  `MineKind == None`, so a mine tile stays unwalkable by itself. `UpgradeBuilding*` does NOT go through
  `RemoveBuilding` (it removes from `_buildings` directly), so `HasBuilding` never gets cleared while
  a building still stands.
- `MineKind = ...` — `GameBootstrapper.Map.cs` `PlaceGoldMines()` local `SetGoldMine(col, row, MineKind)`.
  Starting mines are called out explicitly (`BlueStart` / `RedStart`), neutral mines stay a `foreach`.
  The `startingMines[][]` array is still needed below for the auto-built MiningPosts — **do not delete it.**

**Reads are source-compatible.** ~30 `tile.IsWalkable` read sites needed no edit at all.

**Deliberately NOT changed (phase 3):** `AIOpponentController.cs` 807~809 placement predicate and its
XML comment at 770~773. TDD 「기존 코드 전환 요구」 lists it separately. Only the `HasGoldMine` read at
line 224 was converted. So `grep -rnE "IsWalkable\s*=[^=]" Assets/ --include=*.cs` legitimately returns
**1 comment hit** at `AIOpponentController.cs:771` — that is expected, not a leftover.

**New Domain types, deliberately unreferenced** (`Domain/Hex/TileKind.cs`, `Domain/Hex/MineKind.cs`,
`Domain/Map/{MapType,DecorationDefinition,MapDefinition,MapDefinitionCodec}.cs`)

- All `namespace Hexiege.Domain` (the Domain tree is flat — every file uses that one namespace).
- `MapDefinition` = 상위 필드 + `TileKind[]` row-major (`index = row * Width + col`) + castle/starting-mine
  (`MapObjectPlacement`: tile index + team) + neutral mine (tile index) + `DecorationDefinition` lists.
- `MapDefinitionCodec` = canonical little-endian binary (hand-rolled writes — **`BitConverter` is
  platform-endian and must not be used here**) + SHA-256 over those bytes, hash field itself excluded.
- Nothing calls them. The map generator is phase 2, NGO transfer is phase 3.

**Trap for the next session:** `public TileKind TileKind { get; set; }` plus `TileKind != TileKind.Blocked`
relies on C#'s color-color rule (a property may share its type's name). It is legal; do not "fix" it by
renaming the property.

**Editor playtest result (2026-09-03, temp `Diag=RandomMapPhase1` log, 77 lines):** initial layout 2 castles /
2 starting MiningPosts / 4 mine tiles; all 4 mine tiles unwalkable and **the 2 neutral ones are unwalkable
with no building on them** (direct evidence the computed property derives from state); 🔴 **after demolishing
a MiningPost the tile stays unwalkable** — this is the replacement logic for the removed mine-flag guard and was
the highest-risk point of the whole transition; a normal building's tile goes back to walkable; 43 issued paths
contained 0 unwalkable intermediate tiles; both AI building placements succeeded. **Multiplayer is still
unverified** — this was an editor single-player session only. (Figures relayed by the calling session.)

---

## Deterministic map PRNG — `MapRandom` / `MapRandomStreams` (2026-09-03 phase 2, step A)

Random-map phase 2, step **A** (the input every later step depends on). Plan §4-A of
`Assets/_Project/Docs/_Tasks/2026-09-03/03_14_random-map-phase2-generator/Plan.md`.
Contract single source: `TechnicalDesignDocument.md` 「결정적 PRNG 및 독립 스트림 계약」;
rule single source: `GameSystemRules/GameSystemRules_RandomMap.md` 규칙 3 · 규칙 12.
**When the two disagree, the rules document wins** (the TDD says so itself).

**Files** — both `namespace Hexiege.Domain`, pure C#, no `UnityEngine` and no Core reference.

- `Domain/Map/MapRandom.cs` — SplitMix64. 64-bit state, `unchecked` everywhere.
  `Gamma = 0x9E3779B97F4A7C15`, finalizer multipliers `0xBF58476D1CE4E5B9` / `0x94D049BB133111EB`,
  shifts 30/27/31. Public surface: `Mix64` · `Combine` (static, pure), `NextUInt64` ·
  `NextInt(max)` · `NextInt(min,max)` · `Choose(IReadOnlyList<int>)` · `NextBool` · `DrawCount`.
- `Domain/Map/MapRandomStreams.cs` — fixed integer stream IDs
  `MapSelection=1 · Terrain=2 · MinePlacement=3 · Decoration=4` (0 reserved for "unset"),
  `MaxAttemptCount=100`, `DeriveDomainSeed` / `DeriveAttemptSeed`,
  `CreateMatchStream` (match-level, MapSelection) / `CreateAttemptStream` (per attempt),
  plus the self-check vectors.

**Derivation order (fixed — changing it invalidates every past seed)**

```
domainSeed  = Combine(Combine((uint)mapVersion, rootSeed), (uint)streamId)
attemptSeed = Combine(domainSeed, (uint)attemptIndex)
Combine(seed, salt) = Mix64(seed + Gamma * (salt + 1))
```

`salt + 1` exists because **`Mix64(0) == 0`** (known SplitMix64 finalizer property) — without it a
zero salt would be a no-op. Same reason `NextUInt64` advances the state *before* mixing.

**Why not `% n`**: `NextInt` rejects `r < (2^64 mod bound)` and only then takes the remainder.
Plain modulo is biased and 규칙 3/5 demand equal probability. Rejection chance is `bound / 2^64`.

**How the four TDD guarantees are met** (the four sentences are quoted verbatim in the file header):
one `MapRandom` instance per stream, state lives only inside the instance, and an attempt seed is
recomputed from `(domainSeed, attemptIndex)` — never continued from the previous attempt's generator.
🔴 **Reusing a previous attempt's `MapRandom` instance breaks guarantee 3 instantly.**

**Test vectors live in code, not in a test assembly.** There is no unit-test assembly in this project
(2026-09-03: the only `.asmdef` under `Assets/` is the external `ai.meshy` package). So
`MapRandomStreams.TryRunSelfCheck(out string)` holds hard-coded expectations (computed with an
independent Python implementation) and `AssertSelfCheck()` wraps it with
`[System.Diagnostics.Conditional("UNITY_EDITOR")]`. `TryRunSelfCheck` itself is **not** Conditional so a
future test assembly can call it directly. Anchor values, `mapVersion=1`, `rootSeed=0x0123456789ABCDEF`:

| | |
|---|---|
| `Mix64(1)` | `0x5692161D100B05E5` |
| `Combine(0,0)` = first draw of seed 0 | `0xE220A8397B1DCDAF` |
| domainSeed MapSelection / Terrain / MinePlacement / Decoration | `0x1B2F2F00FA7AD69C` / `0x1626569ABECE1769` / `0xF68B89A15F89931E` / `0xBF73AACBB7A78706` |
| attemptSeed Terrain-0 / -1 / -99 | `0x4E5F400C26BB210B` / `0x75BC33FA43E1A9A4` / `0xCC6B972591720A76` |

🔴 A self-check failure means **the PRNG spec changed**, not that the test is wrong. Decide whether
`MapVersion` must be bumped before touching the constants.

**Config fields (Infrastructure)** — `GameConfig.cs` gained a `[Header("Random Map Test Mode")]` block:
`_mapTestModeEnabled` → `MapTestModeEnabled` (bool, default off) and `_testStartingGold` →
`TestStartingGold` (int, 5000). The public names are fixed by 규칙 3 · 규칙 12 · TDD — **do not rename.**
Serialized in `Assets/_Project/Resources/Config/GameConfig.asset` as `_mapTestModeEnabled: 0` /
`_testStartingGold: 5000`. ⚠️ The pre-existing `_startingGold: 5000` is a **different field**; whether the
two are really the same thing is still unconfirmed (`Research.md` §9-3) — it was left untouched.

> **[🔴 2026-09-15 correction — the paragraph above is kept as the phase-2 record; do not go looking for
> these fields, they are gone.]** 🔴 **Both test-mode fields were deleted** (commit `8c83317`):
> `MapTestModeEnabled` / `TestStartingGold` are no longer in `GameConfig.cs`, and the
> `_mapTestModeEnabled: 0` / `_testStartingGold: 5000` lines are no longer in `GameConfig.asset`
> (verified by grep during the 2026-09-15 doc round — the asset now has only `_startingGold: 5000`).
> ✅ **The "still unconfirmed" question is settled**: they were **different fields whose values merely
> coincided**, and the user confirmed `_startingGold: 5000` is a deliberate test-phase development value
> (planned release value **500**, subject to balancing). **`_startingGold` was correctly left untouched.**
> 🔴 Because the flag sat **inside the canonical byte stream**, deleting it bumped **`MapVersion` 1 → 2**
> and forced the 5 fallback templates to be regenerated → [network-infra.md](network-infra.md) 「Map test
> mode deletion T1~T3」.

**Comment hygiene applied here** (`.claude/mistakes.md` 2026-09-02, the three-times trap): the header
that explains *why* the banned RNG APIs must not be used spells their names in prose, never in dotted
code form, so `grep` for banned APIs over `Assets/` returns 0 hits inside these files. A note in the file
says the phrasing is deliberate — don't "tidy" it back into code form.

**Still not built (steps B~K):** `SymmetricMapBuilder`, `InitialMapStateEvaluator`, the 5 archetype
generators, `NeutralMineSampler`, `MapDefinitionValidator`, fallback templates, the map-prep coordinator,
`MapDefinition` → `HexGrid` projection, predicate switchover, renderer, log keys. Nothing calls
`MapRandom` yet.

**[🔴 2026-09-03 correction — original sentence above kept]** Steps **B and C are now built.** `SymmetricMapBuilder.cs`
(step B, `Domain/Map/`) and `InitialMapStateEvaluator.cs` (step C, below) exist. Still not built: the 5
archetype generators, `NeutralMineSampler`, `MapDefinitionValidator`, fallback templates, the map-prep
coordinator, `MapDefinition` → `HexGrid` projection, predicate switchover, renderer, log keys.
Nothing outside the two files' own self-checks calls them yet.

---

## Initial map state — `InitialMapStateEvaluator` (2026-09-03 phase 2, step C)

Random-map phase 2, step **C**. Plan §4-C of
`Assets/_Project/Docs/_Tasks/2026-09-03/03_14_random-map-phase2-generator/Plan.md`.
Contract single source: `TechnicalDesignDocument.md` 「초기 소유권 단일 소스」 (inside 「`MapDefinition` 정규
데이터 계약」); rule single source: `GameSystemRules/GameSystemRules_RandomMap.md` 규칙 2 · 규칙 13 검증 3번.

**File** — `Assets/_Project/Scripts/Domain/Map/InitialMapStateEvaluator.cs` (+ `.cs.meta`,
guid `33e102f310014010bcfe0b0851d318fd`). `namespace Hexiege.Domain`, pure C#, no `UnityEngine`, no Core.

**Why it exists**: three consumers need the same derivation — the generator (must keep neutral mines off the
protected tiles), the validator (규칙 13 검증 3번), and runtime initial castle/mining-post placement +
ownership. `MapDefinition` stores no per-tile initial owner; castle + starting-mine positions are the only input.

**Shape** — constructor takes a `MapDefinition` and **snapshots** everything (owned / occupied / buildable /
unique / shared / protected sets). ⚠️ Mutating the definition afterwards does not refresh the instance;
make a new evaluator. This is deliberate (the generator asks the same question many times per attempt).

Public surface: `RequiredBuildableTileCount = 10` · `MaxNeighborCount = 6` · `OffsetToCube` / `CubeToOffset` ·
`GetNeighborIndices` (static width/height form + instance form, buffer-filling) · `CollectNeighborIndices` ·
`GetInitialOwnedTiles(team)` · `GetInitialOwner(index)` · `GetBuildableTiles(team)` ·
`GetUniqueBuildableTiles(team)` · `GetUniqueBuildableTileCount(team)` ·
`TryValidateBuildableTileCount(out reason, out blue, out red)` · `GetMineKind` · `HasInitialBuilding` ·
`OccupiedTiles` / `ContestedOwnedTiles` / `SharedBuildableTiles` / `ProtectedTiles` ·
`TryRunSelfCheck(out string)` / `AssertSelfCheck()`.

🔴 **Neighbours must go through cube coordinates.** `MapDefinition` indexes by offset (col,row) row-major, but
hex adjacency is only defined in cube space. The order is always: `HexGrid.OffsetToCube(col,row,FlatTop)` →
`((HexDirection)d).Neighbor(cube)` (`HexDirectionExtensions.Count` = 6) → **even-q inverse back to offset**
(`col = q; row = r + (col - (col & 1)) / 2`) → drop anything outside the grid. Picking "up/down/left/right"
in the offset table is wrong for half the columns and the error is invisible. The project has **no
`CubeToOffset` API** — `InitialMapStateEvaluator.CubeToOffset` is the first one; the same two lines were
previously inlined in `SymmetricMapBuilder.cs` self-check (~line 705).

**Two meanings of 「고유(unique)」 — both implemented**
1. within a team: duplicate coordinates counted once (TDD 판정 3번) — every result is a `HashSet<int>`, so
   this is structural. The castle ring and the starting-mine ring really do overlap (2 tiles per team).
2. across teams: a coordinate in **both** teams' buildable sets is unique to neither, so
   `GetUniqueBuildableTiles` subtracts `SharedBuildableTiles` from both sides. The 10-count check uses this.
   ⚠️ `ProtectedTiles` deliberately does **not** apply (2) — a tile both sides touch still must not get a mine.
   On the canonical layout the overlap is 0, so (1) and (2) give the same answer.

**Measured on the canonical layout** (Blue castle (5,19) via `SetCastlePair` → Red (5,1) by rotation;
case A Blue starting mine (3,19) → Red (7,1); case B (7,19) → (3,1)); terrain otherwise empty:

| | case A | case B |
|---|---|---|
| initial owned tiles per team | 12 (7+7 minus 2 overlap) | 12 |
| contested owned / shared buildable | 0 / 0 | 0 / 0 |
| **unique buildable per team** | **10 / 10** | **10 / 10** |
| protected tiles (occupied 4 + 20) | 24 | 24 |

So 규칙 2's 10 does come out on an empty-terrain map — no fudging was needed.

**Self-check items** (`TryRunSelfCheck`, expectations derived independently in Python before writing the C#):
offset↔cube round trip over all 231 cells · every returned neighbour at cube distance 1, no self, no dupes ·
**exactly 60 cells have fewer than 6 neighbours** (= perimeter 11·2 + 21·2 − 4; interior cells all have 6) ·
`(0,0)` has 2 neighbours and `(5,10)` has 6 · neighbour relation is reciprocal · the two 규칙 2 layouts above ·
and a **negative control**: blocking the pair `(2,19)↔(8,2)` drops both teams to 9 and the count check must
fail. Without the negative control a check that accepts anything would look identical to a correct one.

**Verification without a compiler** (no `dotnet`/`mcs`/`csc`/`mono` in this environment): comment- and
string-stripped bracket/paren stack balance, `using`/namespace inspection, a scripted check that every public
member carries an XML doc, and a Python port of the whole self-check to produce the hard-coded expectations.

**Comment hygiene** (`.claude/mistakes.md` 2026-09-02): no assignment-shaped identifier text in comments
(the row-major index formula is written as prose), no literal mention of retired identifiers.

---

## Archetype generators, step D-1 — `Domain/Map/Generators/` (2026-09-03 phase 2)

Random-map phase 2, step **D-1**: the shared skeleton, the neutral-mine sampler, and the two *open*
archetypes. 협곡형 · 외곽형 · 3갈래형 (D-2) and the validator (E) are **not** built.
Rule single source: `GameSystemRules/GameSystemRules_RandomMap.md` 규칙 1 · 3 · 4 · 5 · 6 · 15.

**Files** (all `namespace Hexiege.Domain`, pure C#, no `UnityEngine`, no Core; each has a fresh 2-line `.cs.meta`,
plus a new `Generators.meta` folder asset)

| file | what |
|---|---|
| `IMapArchetypeGenerator.cs` | contract + `MapStartingMineSide` · `MapGenerationRequest` · `MapCorridorRequirement` · `IMapArchetypeConstraints` · `MapArchetypeConstraints` · `MapGenerationResult` |
| `MapArchetypeGeneratorBase.cs` | template-method `Generate`, **the only place castles/starting mines are placed**, the probe helper, and the shared self-check helpers |
| `NeutralMineSampler.cs` | 규칙 3, type-agnostic |
| `OpenGenerator.cs` | 규칙 4 — adds **no** terrain, draws **zero** from Terrain |
| `ObstacleOpenGenerator.cs` | 규칙 5 |

**Where per-type values live — and why they are split in two**

- Fixed before generation → on the generator: `MapType`, `MinNeutralMineCount` / `MaxNeutralMineCount`,
  `IsNeutralMineCountAllowed` (virtual, so a "even counts only" type needs one override).
- **Decided by the draw** → on `IMapArchetypeConstraints`, produced *per attempt* and carried in
  `MapGenerationResult.Constraints`: `IsNeutralMineForbidden(col,row)` (④), `IsBuildForbidden` (⑤),
  `RequiredCorridors` (⑥). 🔴 Putting ④⑥ on the generator instance would be a bug for D-2 — the canyon's
  corridor width/position is drawn per attempt, so the previous attempt's zone would leak into the next one.
  D-2 fits: canyon/outer fill the forbidden set + corridors, three-lane emits three corridors.

**Common layout is `MapArchetypeGeneratorBase.ApplyCommonLayout(builder, side)`** — public static so the
sampler's self-check reuses it. Only Blue coordinates appear: `SetCastlePair(5,19,Blue)` and
`SetStartingMinePair(3 or 7, 19, Blue)`; the Red side comes from the builder's rotation. Case A uses col 3,
case B col 7.

**The probe trick (`CreateInitialStateProbe`)** — `InitialMapStateEvaluator` needs a finished `MapDefinition`,
but `SymmetricMapBuilder` deliberately never exposes the in-progress one. So the base replays the current
terrain plus the common layout into a *second* builder through `SetPair`/`SetCenter` and evaluates
`probe.Build()`. Never reimplement the protected-tile derivation locally — three consumers must agree.

**Rejection sampling lives in `NeutralMineSampler.TryPickDistinctSlots`** (draw, redraw on a repeat, cap
`MaxRedrawCount = 1000`). `ObstacleOpenGenerator` calls the same helper for its per-row distinct columns, so
규칙 6's "같은 확률 분포에서 다시 뽑는다" has exactly one implementation. Type-level *zone* constraints are
applied by pre-filtering the candidate list, not by redrawing.

**Rejection of a whole attempt is a return value, never an exception**: `MapGenerationResult.IsAccepted`
false + `RejectionReason`, and `Reject` refuses to carry a `Definition` so there is no path to "repair" a
half-built map (규칙 6). A bad `NeutralMineCount` in the request *does* throw — that is a caller bug, not a
bad draw, and must not hide inside the retry loop.

**ObstacleOpen algorithm (규칙 5), the part that is easy to get wrong**

- Draw unit is the **row** (always 11 cells wide → uniform density); the *band* is expressed in **height
  steps** (row·2, +1 on odd columns, 1~41, 21 is the centre line, rotation sends L to 42−L). The two are
  not the same word and the comments say so.
- Rows 3~9, each independently 0/1/2/3/4 obstacles at 20% each, distinct columns. Rows 0~2 stay empty, and
  so does their rotated band (**even cols 19~20, odd cols 18~20** — they differ). The lower projection lands
  on **rows 11~18**, which does not line up with 3~9.
- Centre line = **odd columns of row 10 only** (5 cells). 0/2/4 obstacles at 1/3 each, placed as the pairs
  `(1,10)↔(9,10)` and `(3,10)↔(7,10)`. `(5,10)` is the rotation fixed point and never gets a solo obstacle.
- Zero obstacle pairs → reject the attempt.

**Measured figures (independent Python port, mapVersion 1, attemptIndex 0, rootSeed 0~199)**

| | |
|---|---|
| obstacle total over 200 seeds | **5904**, mean **29.52** (theory 30; sd of the mean ≈ 0.54) |
| attempts rejected in those 200 | 0 |
| rows ever holding an obstacle | 3~18 |
| protected tiles, both mine cases | 24 |
| **neutral-mine candidate pairs, open map** | **100** (= 112 paired non-centre pairs − 12 protected pairs) |
| unique buildable per team | 10 / 10 |

`ObstacleOpenGenerator.SelfCheckExpectedObstacleTotal = 5904` is asserted exactly, plus a soft mean band of
27~33. 🔴 If it fails, the draw order or the probabilities changed — decide whether `MapVersion` must be
bumped before touching the constant.

**Self-check coverage** (`TryRunSelfCheck` / `AssertSelfCheck`, same shape as steps A·B·C; the shared
verifiers `TryVerifyRotationalSymmetry` and `TryCompareDefinitions` are static on the base class):
full-grid rotational symmetry (terrain + castles + starting mines + neutral mines) · forbidden band empty ·
centre line paired-only with the fixed point empty · same seed same map · `DecorationDrawCount == 0`
(규칙 15) · `TerrainDrawCount == 0` for the fully-open type · fully-open blocks nothing beyond the 6
unpaired cells · candidate-pair count and the odd-count centre mine · **a negative control** (leave 2
candidate pairs, ask for 6 mines, it must be refused while 4 still succeeds).

**Hash is deliberately left null** by the generator — it must be computed over the canonical bytes by
whoever exports the map (coordinator), not here.

**Verification without a compiler** (no `dotnet`/`mcs`/`csc`/`mono`): comment/string-stripped bracket
balance, `using`/namespace/banned-reference scan (`UnityEngine` · `Hexiege.Core` · `UnityEditor` all 0 hits),
a scripted XML-doc check over every public/protected member, and a full Python port of the five files that
reproduces every hard-coded expectation above. **Nothing outside the self-checks calls these classes yet.**

---

## Archetype generators, step D-2 — 협곡형 · 외곽형 · 3갈래형 (2026-09-04 phase 2)

Random-map phase 2, step **D-2**. Built on D-1 unchanged — **no D-1 file was edited.**
Rule single source: `GameSystemRules/GameSystemRules_RandomMap.md` 규칙 6 · 7 · 8 · 15.

**Files** (all `namespace Hexiege.Domain`, pure C#, no `UnityEngine`/`Hexiege.Core`/`UnityEditor`;
each with a fresh 2-line `.cs.meta`)

| file | guid | what |
|---|---|---|
| `Domain/Map/Generators/MapBandTable.cs` | `3c1fc168b50c486a84150542ac5a6a55` | shared height-step/band table + `MapTileKindSelector` delegate + `ApplySymmetricTerrain` |
| `Domain/Map/Generators/CanyonGenerator.cs` | `1577a0cac39445739874ee3132d0cfca` | 규칙 6 |
| `Domain/Map/Generators/OuterGenerator.cs` | `43d06f7cb28d4c94b943c2071ea0181d` | 규칙 7 (+ `OuterMassShape` enum) |
| `Domain/Map/Generators/ThreeLaneGenerator.cs` | `cf51381d1f9a43a19bf782e1e272357c` | 규칙 8 |

**Height step is the only safe way to name a band.** `heightStep = row*2 + (col&1)`, range 0~41
(0 is only the 6 unpaired cells), **21 is the centre line**, rotation is `L -> 42-L`
(`MapBandTable.HeightStepSum = 42`). 🔴 **`MapBandTable.CentralBandTileCount = 39` is measured, not
assumed**: height steps 18~24 = even cols rows 9~12 (6x4=24) + odd cols rows 9~11 (5x3=15) = **39**,
asserted in `MapBandTable.TryRunSelfCheck` by building the set and comparing its size. Rows 9~11 is
**not** rotation-closed — that is the negative control in that same self-check.

**The 분리 길이 row-range table lives in ONE place** — `MapBandTable.GetBandRowRange(length, isOddColumn, …)`,
derived from `GetRowRange(minStep, maxStep, …)`, and both `OuterGenerator` and `ThreeLaneGenerator`
read it. Values reproduce 규칙 8's table exactly (5 -> even 8~13 / odd 8~12; 7 -> 7~14 / 7~13;
9 -> 6~15 / 6~14; 11 -> 5~16 / 5~15). minRow is the same for both parities; only maxRow differs by 1.

**Every generator writes rows 0..CenterRow only** (`MapBandTable.ApplySymmetricTerrain`): centre cell
via `SetCenter`, unpaired cells skipped, everything else `SetPair`. Rows 0~10 plus their rotations
cover all 231 cells exactly — no lower-half row number is ever written by hand.

**🔴 The one place D-1's interface did not fit — and how it was absorbed without editing D-1.**
`IMapArchetypeConstraints.IsNeutralMineForbidden(col,row)` is a per-tile predicate, so it cannot express
「대역 안 대응쌍은 **최대 1쌍**」(외곽형 ④) or 「레인당 광산 **최대 1개**」(3갈래형 ④). Solution: the
generator draws **one allowed pair representative** per attempt from the band's eligible pairs and marks
every *other* band tile forbidden. At most one pair can then land in the band, which is exactly the rule.
This costs one extra Terrain draw and, being per attempt, cannot leak into the next attempt.
**Do not "fix" this by adding a count field to the interface without re-reading D-1's rationale.**

**Known design consequence to raise with 기획 (not a bug):** the allowed band pair for 외곽형/3갈래형,
and 3갈래형's odd-count centre mine at (5,10), sit on `TileKind.NoBuild` tiles — a mine you cannot build
a MiningPost on. 협곡형's centre mine is likewise on a NoBuild tile. The rules as written require it.

**Canyon (규칙 6) — the 전환 행 reading that actually satisfies every stated invariant.**
Rule text says "3~8행 중 (11-W)/2 개의 전환 행". Read literally as 6 candidate *rows* it is impossible to
keep both 「3행 폭 11」 and 「8행 폭 W」 (a transition on row 8 cannot land at row 8). So the implementation
picks `k = (11-W)/2` of the **five gaps** 3->4 … 7->8 (`TransitionStepCount = 5`) and drops 2 across each
picked gap. Documented in the file header; `TryVerifyWidthProfile` counts transitions from the output.

**Outer (규칙 7) — how 울퉁불퉁형 satisfies all five constraints with no post-hoc repair.**
Only the half-profile (width by distance from the centre line) is drawn, starting at `maxWidth`, and each
next step is drawn uniformly from `{prev-2, prev, prev+2}` clipped to `[1, maxWidth]`. Centre = max (①),
odd start plus ±2 keeps every width odd (②), width never reaches 0 so consecutive steps always touch near
col 5 (③ — no cavity), the candidate set caps the adjacent difference at 2 (④), and mirroring one
half-profile gives rotational symmetry structurally (⑤). **The constraints are absorbed into the candidate
set, so no rejection/redraw loop exists here.**
마름모형 vs 타원형: with widths limited to 1/3/5 no curve distinguishes them, so the project's operational
definition is the **taper rate** — diamond widens 2 per step from the tip, ellipse 2 per **two** steps.
This is written down in the file header; it is a decision, not a derivation.
🔴 **Outer's parameters cannot be read back from the finished map** — at odd height steps width 1 and 3
look identical (only col 5 exists) and at even steps width 3 and 5 look identical (only cols 4,6). The
self-check therefore **replays the Terrain stream** with the same seed instead of reverse-engineering.
`IsNeutralMineCountAllowed` is overridden to {2,4,6}; odd counts are impossible because the mass always
blocks the rotation centre.

**Hard-coded self-check expectations** (independent Python port, mapVersion 1, attemptIndex 0, seeds 0~199):

| | |
|---|---|
| Canyon corridor width 3 / 5 / 7 counts | **73 / 57 / 70** |
| Canyon NoBuild total | **3522** (= 73x11 + 57x17 + 70x25, hand-derived from the band's open-cell counts) |
| Canyon Blocked total (unpaired 6 excluded) | **11566** |
| Outer & ThreeLane separation length 5/7/9/11 counts | **53 / 58 / 50 / 39** |
| ThreeLane Blocked / NoBuild totals | **3100** (= 2 x 1550, hand-derived) / **15150** (= 9x1550 + 6x200) |
| Outer max width 3 / 5 counts | **99 / 101** |
| Outer shape diamond / ellipse / rugged counts | **72 / 65 / 63** |
| Outer Blocked / NoBuild totals | **4832 / 5302** |

🔴 If one of these fails, the draw order or probabilities changed — decide whether `MapVersion` must be
bumped before touching the constant.

**Negative controls (one per generator, all sharing the same verifier the positive path uses):**
MapBandTable — rows 9~11 must **not** be rotation-closed; Canyon — a profile with an adjacent drop of 4,
and one that never reaches W; Outer — adjacent difference 4, centre not at max width, an even width;
ThreeLane — blocking one lane tile must fail `TryVerifyLaneStructure`.

**Verification without a compiler** (no `dotnet`/`mcs`/`csc`/`mono`): comment/string-stripped bracket
balance, `using`/namespace/banned-reference scan (0 hits for `UnityEngine` · `Hexiege.Core` · `UnityEditor`
· `System.Linq`), a scripted XML-doc check over every public/protected member, a cross-file member-existence
scan, and a full Python port that reproduces every hard-coded number above plus symmetry, connectivity and
corridor-continuity over 200 seeds x 3 types. **Nothing outside the self-checks calls these classes yet**
— the validator (E) and the coordinator are still unbuilt.

## 맵 검증기 E 단계 — 필수 통로 검사(`MapDefinitionValidator`) 구멍을 막았다 (2026-09-07)

`Domain/Map/MapDefinitionValidator.cs` 의 검사 **2**(필수 통로)에 조용한 구멍이 둘 있었다. 둘 다 수정
전후로 **실제 코드를 돌려 재현**했다(아래 mono 절 참조).

| 구멍 | 무엇이 잘못됐나 | 수정 |
|---|---|---|
| ① 빈 높이 단계를 건너뜀 | `heightSteps` 를 `tilesByHeightStep.Keys` 에서 가져왔기 때문에, 통로 타일이 **전부 막힌** 단계는 아예 방문되지 않았다 — 폭 0 으로 재는 대신 병목이 사라져 버렸다 | `MapCorridorRequirement` 가 이제 `MinHeightStep`/`MaxHeightStep` 를 갖는다. 반복은 **선언된 대역 전체**를 훑으며, 대역 밖의 통로 타일은 그 자체가 실패다 |
| ② 광산은 한 단계에서, 폭은 두 단계에서 셌다 | 폭 = `tilesAtStep + pairedTiles` 인데 광산은 `tilesAtStep` 에서만 셌다 → 한 행의 광산 2개가 "단계당 1개" 로 읽혀 통과했다 | 광산도 **같은 두 단계 창**에서 센다. 상수명은 `MaxMinePerCorridorHeightStep` → **`MaxMinePerCorridorWidthWindow`** 로 바꿨다 |
| ③ 선택 인자인 생성기 | `Validate(def, constraints, generator = null)` 이 조용히 규칙 3 의 공통 1~6 범위로 폴백했다 | 2인자 오버로드는 **없앴다.** `generator` 는 필수다(ArgumentNullException) |

- **짝 짓는 규칙은 그대로다**(`step+1` 우선, 없으면 `step-1`, 그것도 없으면 0) — 대역의 끝
  단계가 통과할 수 있는 것이 이 규칙 덕이다. 바뀐 것은 훑는 단계의 집합뿐이다.
- 대역 상수는 다시 만들어 쓰지 않는다: 협곡형/외곽형은 `MapBandTable.CentralBand{Min,Max}HeightStep`,
  3갈래형은 `MapBandTable.GetBand{Min,Max}HeightStep(separationLength)`. 생성자는 회전에 닫혀 있지 않은
  대역(`min + max != MapBandTable.HeightStepSum`, 42)을 거부한다 — 같은 부류의 구멍이기 때문이다.
- 새 음성 대조 **N13**(회전 짝인 두 행을 비움 → 폭 1) 과 **N14**(광산
  `(4,10) (5,10) (6,11)`, 회전에 닫혀 있고 한 폭 창 안에 2개). 둘 다 일부러 회전 대칭으로 만들었다:
  `ExpectFailure(..., 2)` 는 이들이 검사 1 에 걸리면 실패하므로, 대조가 자기 대칭성까지 검사한다.
- 통과율은 **움직이지 않았다**(측당 10만 시도, 시드 0~1999 x 허용 광산 수 x 측 A/B):
  FullyOpen/Canyon/Outer/ThreeLane 100.00%, ObstacleOpen 99.90%(실패 24건, 전부 검사 4 성↔성 도달).
  생성기가 이미 대역 안 광산을 금지하므로 실제로는 ②가 걸리는 일이 드물다.
  **[🔴 2026-09-07 정정 — 원문 유지: 위 줄의 「시드 0~1999 … ObstacleOpen 99.90%(실패 24건)」은
  스윕 범위와 백분율이 서로 어긋나 있었다.]** 실측값은 **시드 0~1999 = 23962/24000 = 99.84%,
  실패 38건**이다. 원문의 「실패 24건」은 **시드 0~999 구간의 값**(11976/12000 = **99.80%**)인데
  범위만 0~1999 로 적혀 어긋난 것으로 보인다(시드 1000~1999 는 11986/12000 = **99.88%**, 실패 14건).
  실패 시드는 **43 · 219 · 486 · 991 · 1221 · 1452 · 1683** 이고 **실패 사유가 전부 검사 4
  (성↔성 도달 불가)** 인 것은 원문이 맞다. **「통과율은 움직이지 않았다」(구멍 수정 전후 동일)는 결론
  자체도 유효하다** — 틀린 것은 스윕 범위와 그에 따른 백분율뿐이다. 근거: 메인 세션이 아래
  「Domain 레이어를 진짜로 컴파일하기」 절의 `mono` 절차로 세 구간(0~999 / 1000~1999 / 0~2000)을
  각각 돌려 실패 시드 목록까지 대조했다.
- **남긴 한계(보고만 하고 고치지 않음):** 폭 **5** 협곡 통로에서는 짝수 단계 하나를 통째로 비워도
  여전히 통과한다 — 짝인 홀수 단계 혼자서 열린 열 3개를 내놓아 규정 폭 3 을 충족하기 때문이며,
  그 3열은 서로 인접하지 않는다. 「비인접 3열」이 폭 3 으로 세어지는가는 규칙의 문제다.
  인접한 세 단계를 비우면 *잡힌다*(폭 0).

## Domain 레이어를 진짜로 컴파일하기 (2026-09-07) — 「컴파일러가 없다」는 종전 전제를 대체한다

`apt-get install -y mono-mcs` 가 에이전트 샌드박스에서 동작한다(`mcs` + `mono`). `Domain/Map/**` +
`Domain/Hex/*` + `Domain/Common/TeamId.cs` 는 **단독 컴파일**된다(Unity 불필요). 그래서 검증기·생성기의
자체 점검과 통과율 스윕을 추론만 하는 것이 아니라 *실행*할 수 있다. 절차:

- 소스를 임시 폴더로 복사한 뒤(프로젝트 트리를 그 자리에서 컴파일하지 말 것)
  `mcs -langversion:latest -r:System.Core.dll -out:run.exe Main.cs src/*.cs` 그리고 `mono run.exe`.
- `mcs` 는 C# 7.2 까지다: `out int _, out int _`(한 호출에 discard 두 개)는 복사본에서 이름을 붙여야 한다.
  이 레이어의 나머지는 손대지 않고 그대로 컴파일된다.
- 수정이 정말로 무언가를 고쳤음을 보이려면, 수정을 **되돌린** 사본을 하나 더 두고 둘 다 돌린다.

🔴 **이 방법으로 찾아낸 기존 컴파일 오류(범위 밖, 당시 미수정):**
`Domain/Map/InitialMapStateEvaluator.cs:858-859` 가 `IReadOnlyCollection<int>`(`GetBuildableTiles` 의
반환)에 `.Contains(occupied)` 를 부르는데 이 파일에는 **`using System.Linq` 가 없다**
— 그 인터페이스에는 `Contains` 가 없으므로 Unity(Roslyn)도 컴파일하지 못한다. 앞서의
"금지 참조 스캔(`System.Linq` 0건)" 은 정작 코드가 필요로 하는 바로 그 using 의 *부재*를 강제했던 것이다.

**[🔴 2026-09-07 correction — 위 문단은 어떻게 발견했는지의 기록으로 그대로 남긴다. 지금은
수정 완료다.]** `CheckCaseIsConsistent` 에서 두 `GetBuildableTiles(...)` 결과를 **반복문 밖에서 한 번**
지역 `HashSet<int>`(`blueBuildable` / `redBuildable`)로 복사하고, 반복문은 그것에 `Contains` 를
부른다. `System.Linq` 는 **도입하지 않았다** — Domain 의 `using System.Linq` 는 여전히 **0**건이다
(Domain 의 `.cs` 파일 49개 전부 실측). 술어는 바이트 단위로 같은 집합 소속 판정이라 검사가 약해지지
않았다. 프로브로 `OccupiedTiles.Count == 4`(반복문이 헛돌지 않음), 건설 가능 10/10, 그리고 음성 대조
(건설 가능한 것으로 알려진 타일을 넣어 봄)가 여전히 검출됨을 확인했다.
증거, 두 사본 모두 `mcs -langversion:latest -target:library` 로 빌드:
**수정 전** = `InitialMapStateEvaluator.cs(858,62): error CS1501`(오류 1건) · **수정 후** = 오류 0 경고 0,
그리고 `mono` 로 실행한 **11**개 `TryRunSelfCheck` 전부 PASS(MapRandomStreams · SymmetricMapBuilder ·
InitialMapStateEvaluator · MapBandTable · NeutralMineSampler · Open/ObstacleOpen/Canyon/Outer/ThreeLane
생성기 · MapDefinitionValidator).

⚠️ **`mcs` 는 `Domain/Map/**` + `Domain/Hex/*` + `Domain/Common/TeamId.cs` 에 대해서만 유효한 오라클이다.**
Domain **전체**를 `mcs` 로 컴파일하면 `Domain/Building/BuildingStats.cs` 에서 가짜 `CS1525` 오류가 13개 난다
— **switch 식(C# 8)** 때문이며, mcs 6.8(최대 C# 7.2)은 파싱하지 못하지만 Unity 의 Roslyn(C# 9)은 받아들인다.
이것을 진짜 오류로 보고하지 말 것. Domain 의 나머지에는 **대신 grep 오라클**을 쓴다: Domain 에는
`using System.Linq` 가 하나도 없으므로 *어떤* Linq 전용 확장 호출이든 그것이 곧 오류다. `Any|All|Where|Select|First|Last|
Single|OrderBy|Sum|Average|Aggregate|Distinct|Concat|Except|Intersect|Union|Skip|Take|Cast|OfType|
ToDictionary|ToLookup|Reverse|Zip|SequenceEqual|ElementAt` → **진짜 히트 0건**(`HexPathfinder.cs:125` 의
`path.Reverse()` 하나는 `List<T>` 의 인스턴스 메서드다), 그리고 약 40개의 `.Contains(` 수신자는 전부
`HashSet<T>`/`List<T>`/`Dictionary<T>` 의 인스턴스 메서드다. **이 부류의 다른 오류는 Domain 에 남아 있지 않다.**

## 무작위 맵 F 단계 — 폴백 템플릿 5개 + 제작 도구 (2026-09-07)

**손으로 그리지 않는다. 생성기에서 뽑는다.** Plan 의 원래 방식(윗절반 수기 지정 + 회전 복제)은
**사용자 승인으로 폐기**됐다. 손으로 그린 맵이 규칙 13 의 검사 전부를 동시에 만족한다는 보장이
없기 때문이다. 실제 방식:

```
유형마다  광산 수 = 그 유형의 MaxNeutralMineCount,  시작 광산 = CaseA 고정
          시드 0 부터 1씩 올리며 생성 → MapDefinitionValidator.Validate 를 완화 없이 통과한 첫 시드 채택
```

채택된 것은 **정의상** 검증 통과본이고, 재생성 정보가 「유형 + 시드 + 광산 수 + A/B」 네 값으로 줄어든다.

| 파일 | 역할 |
|---|---|
| `Domain/Map/MapFallbackTemplateFactory.cs` (1124행) | 순수 로직. `MapFallbackTemplate` 값 객체 + 팩터리 |
| `Assets/Editor/Tools/MapFallbackTemplateBuilder.cs` (342행) | 위를 부르기만 하는 얇은 껍데기. 메뉴 `Hexiege/무작위 맵/1·2` |
| `Assets/_Project/Resources/MapTemplates/*.bytes` | 런타임 로드용 canonical binary 5개 |
| `Assets/_Project/Docs/_Reference/MapTemplateSource/*.md` | 재생성 정보 5개(각 55행) |

🔴 **로직을 Domain 에 두는 이유가 검증 가능성이다.** 이 저장소에는 Unity 가 없어 에디터 도구를
실행할 수 없다. 로직이 순수 C# 이면 `mono` 로 그대로 돌려 **결과물을 실제로 만들고 검증까지** 할 수
있고, 에디터 도구는 같은 로직을 부르므로 두 경로가 어긋날 수 없다. 문서 본문을 만드는 문자열 조립
(`BuildSourceDocument`)까지 Domain 에 둔 것도 같은 이유다 — 에디터로 만든 문서와 mono 로 만든 문서가
글자 하나까지 같아야 하기 때문.

**실측값(mapVersion 1, attemptIndex 0, CaseA, 정상 모드):**

| 유형 | 채택 시드 | 광산 | 초기 골드 | 바이트 | SHA-256 |
|---|---|---|---|---|---|
| FullyOpen | 0 | 6 | 200 | 343 | `4fab6efbb6cb27ec30510a5e8c18dca07729a897e5d9c0f46ba86b62595fbbd9` |
| ObstacleOpen | 0 | 6 | 200 | 343 | `52ed46de30436f20c7a37260ea7bcc4b0104063f0e2a470ae96ef90b658691ee` |
| Canyon | 0 | 4 | 400 | 335 | `314db3fa4a022bb804a12a9b3050c5b38e424d13dc83333afbdf2865e7901082` |
| Outer | 0 | 6 | 200 | 343 | `67f2857cb076023332172257a94b54a3a9765eeb0f7d621138b63a91716df14f` |
| ThreeLane | 0 | 6 | 200 | 343 | `4b84e2b76fb0fc645b9d81c092f854496dc47d1413b855afc6ed839e897ae647` |

**다섯 유형 전부 시드 0 에서 바로 통과했다**(`seedsTried = 1`). 광산 수 4/6 차이 때문에 Canyon 만
8바이트 짧다(중립 광산 int 2개). 이 해시가 바뀌면 생성기의 뽑기 순서·확률이 바뀐 것이므로
`MapVersion` 을 올려야 하는지부터 판단할 것.

🔴 **`MapDefinitionCodec.Encode` 는 `TestModeFlag` 와 `InitialGold` 를 해시 입력에 포함한다**
(canonical 앞머리 40바이트 = int 8개 + ulong 1개). 규칙 12 대로 조정자(G)가 테스트 모드 초기 골드
5000 을 덮어쓰면 **해시를 반드시 다시 계산해야 한다.** 템플릿은 정상 모드 값만 담는다 —
테스트 모드 덮어쓰기는 템플릿의 몫이 아니다.

> **[🔴 2026-09-15 정정 — 위 문단은 `MapVersion = 1` 시절의 기록이라 그대로 두고 덧붙인다]**
> **`TestModeFlag` 는 canonical 바이트열에서 빠졌다**(커밋 `8c83317`). 따라서 **해시 입력에 포함되는 것은
> `InitialGold` 뿐**이고, **canonical 앞머리는 그 고정폭 정수 하나만큼(4바이트) 짧아졌다.**
> 🔴 **그 4바이트가 곧 `MapVersion` 1 → 2 의 이유**이며, **바이트 수 공식은 `315 + 4N`**(N = 중립 광산 수)이다.
> ⚠️ **위 문단의 「테스트 모드 초기 골드 5000 덮어쓰기」 절차는 통째로 사라졌다** — 초기 골드 갈래는
> **광산 수 표 하나**뿐이다. 🔴 **그럼에도 마지막 문장의 취지는 살아 있다: 템플릿은 정상 모드 값만 담는다.**
> 이 형식 변경 때문에 폴백 템플릿 5개를 재생성했고(Canyon 335→331 / 나머지 4개 343→339), 재생성 결과는
> 500/500 왕복 PASS 로 확인됐다 → [network-infra.md](network-infra.md) 「Map test mode deletion T1~T3」.

**`.bytes` 확장자는 선택이 아니다.** Unity 는 `.bytes` 여야 바이너리를 `TextAsset` 으로 임포트한다.
다른 확장자면 `Resources.Load<TextAsset>` 이 런타임에 읽지 못한다. 이름 규칙의 단일 소스는
`GetTemplateAssetName/FileName/ResourcePath` 이며 **G 단계 로더도 이것을 써야** 만드는 쪽과 읽는 쪽이
갈리지 않는다.

**`MapDefinitionCodec.Decode` 는 `Hash` 를 복원하지 않는다**(바이트열에 애초에 없다). 그래서 왕복 검사는
「해시가 복원됐는가」가 아니라 **「다시 계산하면 같은가」**를 봐야 한다.
`MapArchetypeGeneratorBase.TryCompareDefinitions` 는 **지형과 중립 광산만** 본다 — 성·시작 광산·장식·
스칼라 필드까지 보는 왕복 비교는 `MapFallbackTemplateFactory.TryCompareDefinitionsExactly` 다.

**자기 검증은 이제 12종이다**(F 로 1개 추가). `mono` 전량 실행 결과 **12/12 PASS**(합계 약 200ms).
F 의 자기 검증 9단계에는 음성 대조가 들어 있다 — 타일 배열 첫 바이트를 뒤집은 사본이 왕복 비교에서
**반드시 검출돼야** 통과한다(검출하지 못하면 왕복 검사 통과가 근거가 되지 못하므로).

⚠️ **Unity 에디터에서는 아직 한 번도 실행되지 않았다.** 에디터 도구는 `mcs` + Unity 스텁
(`MenuItem`/`EditorUtility`/`AssetDatabase`/`Debug`/`Application.dataPath` + `Hexiege.Application`
네임스페이스 재현)으로 **오류 0 · 경고 0** 컴파일까지만 확인했다.

---

## 무작위 맵 H 단계 — 격자 11×21 + `MapDefinition` → `HexGrid` 투영 (2026-09-07)

**여기서 처음으로 실제 화면이 바뀐다.** A~G 는 아무도 부르지 않는 코드였고, H 가 기존 고정 맵 경로를
무작위 맵으로 갈아끼운다. Plan §1 제거표 제거-1~3 과 §4 H 절이 근거.

| 파일 | 무엇이 바뀌었나 |
|---|---|
| `Resources/Config/GameConfig.asset` | FlatTop `GridWidth 10→11` · `GridHeight 20→21`. **PointyTop(7×17)은 무변경** |
| `Infrastructure/Config/GameConfig.cs` | FlatTop 코드 기본값 `10×29 → 11×21`. `.asset` 이 실행 권위지만 코드 기본값이 다르면 「세 번째 값」이 남는다 |
| `Application/UseCases/MapProjectionUseCase.cs` (신설, guid `12b78cbe79624d4281c93f738a46feb9`) | 순수 C#. `Project(MapDefinition, HexGrid)` |
| `Bootstrap/GameBootstrapper.Map.cs` | `LoadMap` 3-A 단계 신설 + 하드코딩 배치 주석 비활성화 |
| `Bootstrap/GameBootstrapper.cs` | `_mapPreparation` / `_mapProjection` 필드 + 게터 2개 + `NetworkInterimRootSeed` 상수 |

### `MapProjectionUseCase` — 순수 C# 이라 mono 로 검증된다

`static class`(보관 상태 0). `Project` 는 **모든 실패 판정을 대입 전에 끝낸다** — 중간에 실패하면
격자가 「절반만 새 맵」인 상태로 남아 원인을 못 찾는다. 결과 객체 `MapProjectionResult` 는
`Castles` / `StartingMines`(`MapTeamPlacement` = HexCoord + TeamId) / `NeutralMines`(HexCoord) 를 돌려주고,
**실제 건물 배치는 하지 않는다**(종족·팩터리가 필요해 Bootstrap 의 몫).

- `TileKind` ← `definition.Tiles[index]` 전 칸. `MineKind` 는 **매번 `None` 으로 되돌린 뒤** 목록으로 다시
  칠한다 → 같은 격자에 다른 맵을 재투영해도 이전 광산이 남지 않는다(재경기 경로에서 실제로 일어난다).
- `HasBuilding` · 소유권은 **건드리지 않는다.** 초기 소유권은 성·시작 채굴소를 세울 때
  `BuildingPlacementUseCase` 가 자기 타일 + 인접 타일을 칠하며 자연히 생긴다 —
  `InitialMapStateEvaluator`(C) 와 **입력이 같아 결과도 같다.** 그래서 소유권을 두 번 계산하지 않는다.
- 🔴 **방향 불일치 검출**: 인덱스→좌표 변환에 `definition.Orientation` 을 쓰고 `grid.HasTile` 로 확인하므로,
  PointyTop 격자에 투영하면 반드시 실패한다(자체 점검의 음성 대조 중 하나).
- 자체 점검 7종(전 칸 대조 · 광산 종류 · 성 좌표 · 소유권/HasBuilding 무변경 · 재투영 · 음성 대조 4개).

### 🔴 1단계에서 못 지웠던 「숨은 참조」를 이번에 끊었다

`PlaceGoldMines` 의 **시작 채굴소 자동 건설이 `startingMines[][]` 배열 좌표를 직접 읽고 있었다.**
그래서 1단계에서는 배열을 지우지 못했다. H 에서는 채굴소 좌표를 **`MapDefinition.StartingMines` →
투영 결과 `StartingMines`** 에서 받는다. 이제 `GameBootstrapper.Map.cs` 의
`startingMines` / `neutralMines` / `SetGoldMine` 히트는 **전부 `//` 주석 줄**이다.

`// [2단계 대체 대기]` 표식 = 코드 **2건**(`PlaceCastles` · `PlaceGoldMines`) + `Plan.md` 2건.
최종 삭제 후 코드 0건이 완료의 기계적 증거다.

⚠️ **주석 비활성화의 부작용**: 주석 안에 `tile.MineKind = mineKind;` 같은 **대입 모양 문자열**이 남아 있다.
「MineKind 를 쓰는 자리」를 grep 으로 세면 오탐이 된다(`.claude/mistakes.md` 2026-09-02 항목과 같은 부류).
Plan 이 주석 비활성화를 지시했으므로 그대로 두되, 그 grep 을 쓸 때는 주석을 걷어내고 셀 것.

### root seed 를 어디서 만들고 어디에 두는가

`GameBootstrapper.Map.cs` `CreateRootSeed()`. 싱글은 `Guid.NewGuid()` 앞 8바이트 ^ `DateTime.UtcNow.Ticks`
(**`UnityEngine.Random` · `GetHashCode` 미사용** — 맵 생성 계통의 금지 API 와 혼동될 여지를 남기지 않는다).
결과는 `_mapPreparation`(= `MapPreparationResult`, `RootSeed` 포함)에 보관하고 `GetLastMapPreparation()`
으로 꺼낸다. **K 단계는 이 게터에서 규칙 12 의 11개 항목을 전부 얻을 수 있다.**

🔴 **멀티는 고정 seed `NetworkInterimRootSeed = 1`.** Host 권위 seed 전송이 3단계라, 지금 양쪽이
각자 뽑으면 서로 다른 맵을 본다. 「같은 seed → 같은 맵」(규칙 12)에 기대어 전송 없이 일치시킨
**임시 조치**이며 멀티는 당분간 매 판 같은 맵이다. **사용자 확인이 필요한 판단**으로 보고했다.

### 실행 모델 — `LoadMap` 은 동기 그대로

메인 세션 실측(`Prepare` 300회, 데스크톱 mono): 중앙값 0ms · 95번째 0ms · 최대 7ms. 첫 시도 통과율이
사실상 100% 라 실제로는 생성·검증 1회로 끝난다. 코루틴화는 호출부 전체를 흔들고 H 는 이미 가장
위험한 단계라 **개조를 겹치지 않는다.** 「부르기 전 한 프레임 넘기는 것이 이상적」은 `PrepareAndProjectMap`
XML 주석에 남겨 뒀다.

### 격자 크기 변경을 따라 움직이는 것 (전부 매개변수화돼 있어 코드 수정 0건)

`HexMetrics.GridCenter` · `ComputeMapWorldBounds` · `IsWithinMapBounds` · `ClampToMapBounds` 는 전부
`gridWidth/gridHeight` 인자를 받고, 호출부는 `oc.GridWidth/GridHeight`(Setup.cs 499·516·518,
Map.cs 96, Network.cs 80) 또는 `_grid.Width/Height`(Setup.cs 395·569·571 스킬 조준 람다)를 넘긴다.
**`GridWidth`/`GridHeight` 를 참조하는 자리는 `GameConfig.cs` 정의 4곳 외에 전부 `oc.` 경유**(grep 실측).

FlatTop TileWidth 1.0 · TileHeight 0.866 기준 실제 변화값:

| | 10×20 | 11×21 |
|---|---|---|
| `GridCenter` (x, z) | (3.375, −8.4435) | (3.75, −8.66) |
| 맵 월드 경계 (minX, minZ, maxX, maxZ) | (−0.5, −17.32, 7.25, 0.433) | (−0.5, −18.186, 8.0, 0.433) |
| 카메라 clamp size (x, z) | (10.75, 20.887) | (11.5, 21.32) |

### 실측 — `mcs` + `mono` 로 실제 실행

- 자체 점검 **14종 전원 PASS**(기존 13 + `MapProjectionUseCase` 신설 1).
- **end-to-end 프로브**: 시드 0~199 를 `Prepare` → `Project` → 231칸 전수 대조. **실패 0건.**
  `TileKind` 전 칸 일치 · `MineKind` 전 칸 일치 · `HasBuilding` 전부 false · 소유권 전부 Neutral ·
  성 2 / 시작 광산 2 / 중립 광산 = `NeutralMineCount` · 성 타일은 항상 `Normal` + 광산 없음 + 이동 가능.
  최대 소요 24ms(첫 JIT 포함). 같은 seed 두 번 → 같은 해시.
- **유형별 타일 구성 실측**(시드 0~499, 정상 모드, 평균 칸수):

  | 유형 | Normal | NoBuild | Blocked |
  |---|---|---|---|
  | FullyOpen | 225.0 | 0 | 6.0 |
  | ObstacleOpen | 194.6 | 0 | 36.4 |
  | Canyon | 148.8 | 17.2 | 65.0 |
  | Outer | 172.9 | 26.8 | 31.3 |
  | ThreeLane | 129.9 | 78.9 | 22.2 |

  🔴 **`Blocked` 는 항상 최소 6칸이다** — 짝수 열 0행 6칸은 회전 상대가 격자 밖이라 `SymmetricMapBuilder`
  가 영구 `Blocked` 로 고정한다(규칙 10). 231칸 중 실제 사용 225칸.

🔴 **`UnityEngine` 을 쓰는 파일은 컴파일 검증 불가**: `GameBootstrapper.*` · `GameConfig.cs` 는 mono 로
빌드할 수 없다. 중괄호/괄호 균형(주석·문자열 스트립 후 0) · 금지 grep(`Application.` 0건) · 타입/using
소재 확인까지만 했고, **컴파일 확인은 Unity 에디터에서만 가능하다.**

### H 시점의 의도된 미완 (I·J·K 범위 — 화면에서 이렇게 보인다)

- `Blocked` 타일이 **여전히 일반 타일처럼 그려진다**(J 단계). 눈에는 평범한데 유닛이 못 지나간다
  = 「보이지 않는 벽」. `Blocked` 는 `IsWalkable` 이 false 라 건설도 이미 막혀 있다.
- `NoBuild` 타일에 **빗금이 없고 건설도 막히지 않는다**(J·I 단계). 지금 판정은 `IsWalkable` 뿐이라
  `NoBuild` 는 일반 타일과 구분되지 않는다.
- `MapPreparationResult.InitialGold`(광산 수 표 / 테스트 모드 5000)를 **아직 아무도 쓰지 않는다.**
  초기 골드는 여전히 `GameConfig.StartingGold`. H 의 파일 4개 목록에 없어 범위 밖으로 두고 보고만 했다.
  > **[🔴 2026-09-15 정정 — 원문 유지: 괄호 안 「테스트 모드 5000」 갈래만 사라졌다**(커밋 `8c83317`).
  > 이제 `InitialGold` 는 **광산 수 표 하나**에서만 나온다. 🔴 **「아직 아무도 쓰지 않는다」와 「초기 골드는
  > 여전히 `GameConfig.StartingGold`」는 2026-09-15 현재에도 그대로 참이다 — 함께 무효로 읽지 말 것.**
  > 사용자가 「추후 밸런싱과 함께 다시 작업」으로 확정했고 `ROADMAP.md` 에 행이 서 있다]**

---

## 무작위 맵 2단계 J — 렌더러 + 클릭 판정 순서 (2026-09-07, 실기 미검증)

Plan 의 I → J 순서를 **J → I 로 바꿔** 진행했다(사용자 승인). 이번 단계는 **보이는 것과 클릭 반응만**
바꾸고, 건설 가능/후보/점령 **판정 조건 전환은 손대지 않았다**(I 단계 그대로 남아 있다).

### 고친 파일 4개

| 파일 | 무엇을 |
|---|---|
| `Presentation/Grid/HexGridRenderer.cs` | `Blocked` 는 **Instantiate 자체를 건너뛴다**(`continue`) · `NoBuild` 는 타일 생성 후 자식 `NoBuildHatch` 를 붙인다 · 빗금 상수/메시/머티리얼 |
| `Application/UseCases/GridInteractionUseCase.cs` | `TileClickOutcome` enum 신설 + `SelectTileByKind(worldPos, localTeam)` 신설 · 토글·이벤트 발행을 `ApplySelection` 으로 공통화 |
| `Presentation/Input/InputHandler.cs` | `HandleClick` 꼬리(옛 4·5번)를 `SelectTileByKind` 결과 분기로 교체 · `CloseBuildingPlacementPanel()` 헬퍼 |
| `Application/Events/ToastKey.cs` + `Resources/Config/ToastMessageConfig.asset` | `BuildingNotAllowed`(= key 5) 신설, 문구 「이 타일에는 건설할 수 없습니다」 |

### `Blocked` 는 「투명하게 그린다」가 아니라 「만들지 않는다」

`RenderGrid` 의 타일 루프 맨 앞에서 `if (tile.TileKind == TileKind.Blocked) continue;`.
그래서 그 좌표에는 메시도 **MeshCollider 도 HexTileView 도** 생기지 않는다.
🔴 투명 머티리얼로 처리하면 collider 가 남아 클릭이 잡히고 판정 순서가 통째로 무의미해진다.

⚠️ **부작용(알고 남긴 것)**: `HexGridRenderer.TileViews` / `GetTileView` 에 `Blocked` 좌표가 없다.
「논리 격자에는 있는데 화면에는 없는 좌표」가 생긴다. 2026-09-07 실측으로 이 두 API 의 **외부 호출자는
0건**이라 지금은 안전하지만, 새로 쓸 때는 null 을 전제해야 한다.

### `NoBuild` 빗금 — 선택 하이라이트와 동시에 보이는 것의 근거

빗금은 타일의 **자식 GameObject**(`NoBuildHatch`, MeshFilter + MeshRenderer, **collider 없음**)다.
선택 하이라이트는 `HexTileView.UpdateColor()` 가 **타일 자신의 머티리얼 `_BaseColor`** 만 곱해 바꾸므로
자식인 빗금에는 닿지 않는다 → **구조적으로** 둘이 서로를 대체할 수 없다.

- 메시는 45도 대각선 얇은 사각형 3개(정점 12·삼각형 6)를 **정적 캐시 1개**로 공유한다(231칸 대응).
- 수치는 **코드 상수**다(`HatchHalfLength 0.34` / `HatchHalfWidth 0.0375` / `HatchSpacing 0.19` /
  `HatchYOffset 0.06`). `[SerializeField]` 로 빼지 않은 이유는 씬에 이미 있는 컴포넌트에서
  **Inspector 값이 0 으로 저장돼 빗금이 사라지는 사고**를 원천 차단하기 위해서다(Inspector 우선 원칙).
- `HexTile.prefab` 실측: 정육각형 FlatTop · 외접원 반지름 0.5 · 윗면 y=+0.05 · 아랫면 y=-0.05.
  위 상수 조합에서 빗금 3개의 **꼭짓점 12개가 전부 육각형 내부**임을 기하 계산으로 확인했다.
- 머티리얼 셰이더는 1순위 `Hexiege/SkillAimOverlay`(스킬 조준원의 지면 데칼 셰이더 재사용),
  2순위 `Sprites/Default`. 🔴 **`Shader.Find` 라 빌드에서 스트립될 수 있다** — 에디터 실기는 문제없지만
  플레이어 빌드에서 빗금이 안 보이면 Always Included Shaders 등록을 먼저 의심할 것(미조치, 범위 밖).
  **[🔴 2026-09-08 correction — 위 문장은 그대로 남긴다. 아래 「J-2」에서 조치했고, 당시 진단도
  정확하지는 않았다: 실제로는 `Game.unity` → `Materials/SkillAimOverlay.mat` → 셰이더 참조 사슬 덕분에
  빌드에서도 `Shader.Find` 가 성공하고 있었다. 문제는 「깨진다」가 아니라 「남의 참조에 얹혀 있다」였다.]**

### 클릭 판정 순서가 실제로 사는 곳

🔴 **규칙 문서는 「`GridInteractionUseCase` 가 다음 순서로 처리한다」고 적었지만, 1·2번은 코드상
`InputHandler.HandleClick` 에 있다**(건물 패널·채굴소 팝업은 Presentation 의 일이라 그렇게 될 수밖에 없다).
J 에서는 그 사실을 바꾸지 않고, `HandleClick` 의 주석 번호를 규칙 5 와 같은 1~5 로 맞추고
3~5번의 **판정만** `GridInteractionUseCase.SelectTileByKind` 로 내렸다(패널 닫기·토스트는 InputHandler).

`InputHandler.HandleClick` 실제 읽히는 순서(2026-09-07 실측 행번호):
`1.`268 건물 → `2.`341 광산/MiningPost → `3~5.`357 `SelectTileByKind` → `3.`370 → `4-a.`378 →
`4-b.`386 → `5.`394.

⚠️ **옛 5번의 `SelectTileAt` 재호출을 제거**했다. `SelectTileByKind` 가 이미 선택했으므로 한 번 더 부르면
**같은 타일 재클릭 = 토글**로 잡혀 방금 켠 하이라이트가 즉시 꺼진다.

⚠️ **격자 밖(빈 공간) 클릭도 이제 배치 패널을 닫는다.** 종전에는 닫지 않았다. 규칙 6 의 제목이
「막힌 타일 **또는 빈 공간** 클릭」이라 의도된 변경이다.

🔴 **`InputHandler` 의 클릭 좌표는 collider 가 아니라 XZ 평면 수학 레이캐스트로 구한다**
(`ScreenToXZPlane` → `Plane.Raycast`, `InputHandler.cs:465`). 그래서 `Blocked` 타일을 안 만들어도
**그 자리의 헥스 좌표는 정상적으로 계산되고 `_grid.HasTile` 도 true 다** → "빈 공간 클릭" 의 대부분은
`SelectTileByKind` 의 **격자 밖 분기가 아니라 `Blocked` 분기**가 받는다. collider 를 만들지 않는 것은
이 경로가 아니라 **다른 물리 레이캐스트 경로에 잡히지 않게** 하는 조치다.

### 검증 (2026-09-07)

- 자체 점검 **14종 전원 PASS**(`mcs` + `mono`, 회귀 확인용 — Domain/Map 은 이번에 안 건드렸다).
- 🔴 **`GridInteractionUseCase.cs` 는 `UnityEngine.Vector3` 를 쓴다** — mono 단독 컴파일 불가.
  대신 **실제 파일 그대로**를 `UnityEngine.Vector3` · `GameEvents`/`TileSelectedEvent` 스텁과 함께
  `mcs` 로 빌드해 **판정 15항목을 실행 검증**했다(Blocked 무이벤트 · NoBuild 자기팀/적/중립 ·
  격자 밖 · 토글 회귀 포함, 전원 PASS). 스텁 컴파일이지 **Unity 컴파일은 아니다**.
- 🔴 **`HexGridRenderer.cs` · `InputHandler.cs` 는 컴파일 검증 불가**(Unity 의존). 중괄호/괄호/대괄호
  균형 0 · `Application.` 금지 grep 0건 · raw `Debug.Log` 0건 · 새 `LogEvent` 키 0건까지만 확인했다.

---

## 무작위 맵 2단계 J-2 — 빗금 셰이더 확보 방식 전환 (2026-09-08, 실기 미검증)

J 에서 `Shader.Find("Hexiege/SkillAimOverlay")` 로 잡던 빗금 머티리얼을 **Resources 의 전용 에셋**으로
바꿨다. 빗금 모양·위치·클릭 판정·렌더링 로직은 건드리지 않았다.

### 왜 바꿨나 — 「지금 깨진다」가 아니라 「조용히 깨진다」

셰이더가 빌드에 들어가던 근거는 **다른 기능의 참조 사슬**이었다:

```
Assets/_Project/Shaders/SkillAimOverlay.shader  (guid 32a13eb796b8bae43bb9e6ce43f5c783)
  ← Assets/_Project/Materials/SkillAimOverlay.mat (guid b496f88efac2be44e9904baa1a2ce965)
      ← Assets/_Project/Scenes/Game.unity 가 참조
```

즉 **스킬 조준 UI 를 빼거나 그 머티리얼을 바꾸면 빗금이 소리 없이 사라진다.** 에디터에는 계속 보이므로
빌드에서만 드러난다. 2순위 `Sprites/Default` 도 URP 프로젝트라 분홍이 될 수 있다.

### 신설 에셋

| 파일 | GUID | 비고 |
|---|---|---|
| `Assets/_Project/Resources/Materials.meta` | `2e70d8e249f44331a33d0f12beb0bf0b` | 폴더 meta (선례: `Resources/MapTemplates.meta`) |
| `Assets/_Project/Resources/Materials/NoBuildHatch.mat` | — | `SkillAimOverlay.mat` 복제 후 이름·`_Color` 만 변경 |
| `.../NoBuildHatch.mat.meta` | `c52b10fd7be9431aa7258576a42e9da7` | 저장소 전수 대조로 유일 확인 |

- 셰이더 참조 GUID = `32a13eb796b8bae43bb9e6ce43f5c783`(원본과 동일, 실측 대조).
- `_Color = (0.12, 0.12, 0.12, 0.62)` — 종전 코드 상수 `HatchColor` 를 **그대로 옮긴 값**(변경 없음).
- 🔴 **Resources 아래에 있으면 아무도 참조하지 않아도 빌드에 포함된다.** 머티리얼이 셰이더를
  참조하므로 셰이더도 함께 들어간다. 이제 다른 기능에 얹혀 있지 않다.

### 코드 변경 — `Presentation/Grid/HexGridRenderer.cs` 1파일

- 상수 `HatchMaterialResourcePath = "Materials/NoBuildHatch"` 신설(경로 문자열은 여기 한 곳뿐).
  🔴 `Resources.Load` 경로는 **Resources 폴더 다음부터, 확장자 없이**
  (선례: `MapFallbackTemplateFactory.GetTemplateResourcePath`).
- `GetHatchMaterial()` 순서: ① `Resources.Load<Material>` → 찾으면 **에셋을 그대로 공유**해서 쓴다.
  🔴 **코드가 색을 다시 칠하지 않는다** — 인스펙터 조정 가능하게 만드는 것이 목적이라 덮어쓰면 의미가 없다.
  복제하지 않으므로 머티리얼 인스턴스도 늘지 않는다.
  ② 못 찾으면 `GameLog.Dev.Warn`(「전용 머티리얼 에셋을 찾지 못했다」, `Path=Resources/...`)을 남기고
  기존 `Shader.Find` 경로를 **최후 수단**으로 탄다. 이때만 코드 상수 `HatchColor` 를 칠한다.
  ③ 셰이더까지 없으면 종전대로 `null` 반환 → 빗금만 생략, 타일은 정상.
- 새 `LogEvent` 키는 만들지 않았다(K 단계 범위). `GameLog.Dev` 만 쓴다.
- `HatchColor` 는 **삭제하지 않고 최후 수단 전용**으로 남겼다(주석에 명시).

**빗금 색을 바꾸고 싶으면 `Assets/_Project/Resources/Materials/NoBuildHatch.mat` 의 `_Color` 하나만 만진다.**

### 검증 (2026-09-08)

- 확인함: 셰이더 GUID 대조 일치 · 새 GUID 2개 저장소 전수 대조 **각각 1회만 등장**(자기 meta) ·
  `Resources/Materials/NoBuildHatch` 경로가 다른 Resources 루트(`Assets/Resources`, TextMesh Pro,
  ai.meshy)와 **충돌 없음** · `.mat` 은 원본과 **2줄만 다름**(`m_Name`, `_Color`) ·
  중괄호/괄호/대괄호 균형 0(주석·문자열 스트립 후) · `Application.` 0건 · raw `Debug.Log` 0건 ·
  `LogEvent.` 0건 · `GameLog.Dev.Warn(system, className, message, data)` 4인자 시그니처 일치.
- 회귀: Domain 자체 점검 **14종 전원 PASS**(`mcs` + `mono`, 이번에 Domain 은 안 건드렸다).
- 🔴 **확인 불가**: `HexGridRenderer.cs` 는 `UnityEngine` 의존이라 **컴파일 검증을 못 한다.**
  Unity 에디터에서만 확인된다. 실기(빌드 포함 여부·빗금 표시)도 미검증.

---

## 무작위 맵 2단계 I — 판정 조건 전환 (2026-09-08, 실기 미검증)

J 가 **보이는 것과 클릭 반응**만 고쳤다면, I 는 **판정 그 자체**를 규칙 문서 5장 판정표에 맞췄다.
J 뒤에 남아 있던 불일치는 이것이었다: 사람이 빗금 타일을 탭하면 패널이 안 열리는데,
**AI 와 내부 판정은 여전히 `IsWalkable` 을 읽어 `TileKind.NoBuild` 타일에 건물을 그대로 지었다.**

### 🔴 핵심 — `IsWalkable` 은 건설 판정이 아니다

| `TileKind` | 이동 | 점령 | 일반 건설 | MiningPost |
|---|---|---|---|---|
| `Normal` | O | O | O | 광산 타일일 때만 |
| `NoBuild` | O | O | **X** | **예외로 허용** |
| `Blocked` | X | X | X | X |

일반 건설 조건과 `IsWalkable` 의 **유일한 차이는 `Blocked 아님` → `Normal 임`** 하나다.
그래서 `NoBuild` 가 전부 통과하고 있었다. 한 글자 차이라 눈으로는 안 보인다.

### 신설한 계산 프로퍼티 3종 (`Domain/Hex/HexTile.cs`)

`IsWalkable` 바로 아래. 전부 **setter 없음**(`IsWalkable` 과 같은 이유).

- `AcceptsGeneralBuilding => TileKind == TileKind.Normal && MineKind == MineKind.None && !HasBuilding`
- `AcceptsMiningPost     => TileKind != TileKind.Blocked && MineKind != MineKind.None && !HasBuilding`
- `AcceptsCapture        => TileKind != TileKind.Blocked`

**이름을 `Accepts~` 로 지은 이유**: `CanPlaceBuilding` 은 `BuildingPlacementUseCase` 에 **이미 있고
그쪽은 소유권까지 포함한 최종 판정**이다. Domain 프로퍼티에 같은 이름을 쓰면 반드시 혼동된다.
`Accepts~` 는 「타일 쪽 몫만 답한다」가 이름에 드러난다.

🔴 **소유권은 이 프로퍼티에 넣을 수 없다** — 팀에 따라 답이 달라지므로(같은 타일이 Blue 에겐 O,
Red 에겐 X) 팀을 인자로 받지 않는 `HexTile` 은 답을 낼 수 없다. **호출부에 그대로 남는다.**
파일 주석에 이 사실을 명시했다. 안 적으면 다음 사람이 프로퍼티만 보고 판정이 끝났다고 착각한다.

`AcceptsCapture` 는 비교 한 번뿐인데도 프로퍼티로 뒀다. 판정표의 3열(이동/점령/건설)이 코드에서도
나란히 보여야 「점령은 어디서 판정하지」를 찾아 헤매지 않고, 호출부에 `TileKind != Blocked` 를
직접 적으면 다음 규칙 변경 때 「이동/건설은 고쳤는데 점령만 안 고침」이 또 생기기 때문이다.

### 고친 자리 (4파일 7곳 + 함께 옮긴 주석)

| 파일 | 자리 | 무엇을 |
|---|---|---|
| `Domain/Hex/HexTile.cs` | `:88~186` 신설 | 판정표 주석 + `Accepts~` 3종. 파일 머리 목록에도 추가 |
| `Application/UseCases/BuildingPlacementUseCase.cs` | `:83` `PlaceBuilding` | `!IsWalkable` → `!AcceptsGeneralBuilding` |
| 〃 | `:107` `PlaceMiningPost` | `MineKind == None` 검사 → `!AcceptsMiningPost`(= `Blocked` 가드 추가) |
| 〃 | `:232` `CanPlaceBuilding` | `IsWalkable` → `AcceptsGeneralBuilding` |
| 〃 | `:250` `CanPlaceBuildingType` MiningPost 분기 | `MineKind != None` → `AcceptsMiningPost` |
| 〃 | `:256` 같은 메서드 일반 건물 분기 | `IsWalkable` → `AcceptsGeneralBuilding` |
| 〃 | `:8~10` · `:55~58` · `:238~239` | 어긋난 주석 3곳 |
| `Application/Services/AIOpponentController.cs` | `:810` | `neighbor.IsWalkable` → `neighbor.AcceptsGeneralBuilding` |
| 〃 | `:771~774` | XML 주석 「Red 소유 + IsWalkable=true」 |
| `Application/Services/TileOwnershipService.cs` | `:187~200` | `SetOwner` 앞에 `AcceptsCapture` 가드 |

### 🔴 손대면 안 되는 곳 (전부 그대로 뒀다)

- `HexPathfinder` · `CongestionAwarePathfinder` · `HexFlowField` · `UnitMovementUseCase` ·
  `UnitSpawnUseCase` · `HexGrid.GetWalkableNeighbors` · `UnitView` 의 `IsWalkable` — **이동 판정이
  맞다.** 판정표대로 `NoBuild` 를 통과시켜야 한다.
- `AIOpponentController` 의 **BFS 확장 조건** `if (neighbor.Owner == AiTeam) queue.Enqueue(nc);`
  — 여기를 건설 조건으로 좁히면 **빗금 구역 너머의 AI 영토가 탐색에서 통째로 끊긴다**
  (`NoBuild` 는 점령되므로 그 위를 지나 탐색이 이어져야 한다). 주석으로 경고를 박아 뒀다.
- `NetworkTileSync.cs:213` — 서버가 이미 판정한 결과를 클라가 반영하는 자리.

### `TileOwnershipService` 점령 가드는 실제로 도달 가능하다 (추정 아님)

근거: `Presentation/Unit/UnitView.cs:1503`
`transform.position += moveDir.normalized * liveWorldSpeed * Time.deltaTime;`
— **[전투 이동]은 경로 없이 적을 향해 직선으로 움직인다.** 타일 중심을 잇는 선 위에 있지 않다.
그런데 `TileOwnershipService` 는 도메인 좌표가 아니라 그 `Transform.position` 을 매 프레임 읽어
`WorldToHex` 로 **반올림**한다(파일 머리말이 이 서비스의 존재 이유로 그렇게 적고 있다).
따라서 막힌 칸 위를 스쳐 지나가는 순간의 위치가 그 칸으로 반올림될 수 있다.
(중심→중심 Lerp 만이라면 두 육각형의 합집합 안이라 제3의 칸으로 반올림되지 않는다. 도달 가능하게
만드는 것은 전투 추격 이동이다.)

### `GetBuildingAt`(딕셔너리) vs `HasBuilding`(타일 플래그) 중복 판정 — 확인한 사실

`AcceptsMiningPost` 안에 `!HasBuilding` 이 있고 호출부에는 `GetBuildingAt(...) == null` 이 남아
**같은 것을 두 번 본다.** 지시대로 딕셔너리 검사를 권위로 두고 그대로 남겼다. 어긋날 수 있는
경로를 전수로 훑은 결과 **현재 코드에는 없다**:

- `PlaceBuildingInternal` · `PlaceBuildingWithId` = 둘 다 켬 / `RemoveBuilding` = 둘 다 끔.
- `UpgradeBuilding*` 는 `RemoveBuilding` 을 타지 않고 `_buildings` 에서 직접 빼며
  `_buildingsByPosition[pos]` 를 새 인스턴스로 교체한다 → 건물은 계속 서 있고 `HasBuilding` 도 true.
  일관적이다.
- `RemoveBuilding` 의 `ReferenceEquals` 가드는 방어용이며, 그 전제(같은 좌표에 다른 인스턴스가
  이미 매핑된 채 `_buildings` 에 옛 id 가 남아 있음)를 만드는 경로가 두 업그레이드 메서드 어디에도
  없다(둘 다 `_buildings.Remove` 를 먼저 한다).
- `Clear()` 는 딕셔너리 2개만 비우고 `HasBuilding` 은 안 내린다 → **겉보기 구멍**이지만,
  `GameBootstrapper.Map.cs:412` 가 `new HexGrid(width, height, ...)` 로 타일을 통째로 새로 만들어
  `HasBuilding` 이 기본값 false 로 되돌아간다. 실질 무해.

### 검증 (2026-09-08) — 실제로 컴파일한 것과 못 한 것

- ✅ **실제 컴파일·실행**: `Domain/Hex/*` + `Domain/Map/**` + `Domain/Common/TeamId.cs` 를
  `mcs -langversion:latest` 로 빌드(**오류 0 · 경고 0**) 후 `mono` 로 판정표 대조를 실행.
  `TileKind` 3종 × (이동/점령/일반 건설/MiningPost) **15개 단정 전원 PASS**,
  규칙 문서 5장 판정표와 칸 단위로 일치. 회귀 단정도 PASS:
  **`TileKind.Normal` 인 8조합(MineKind 4 × HasBuilding 2)에서 `AcceptsGeneralBuilding` 과
  `IsWalkable` 이 완전히 같다** = `Normal` 타일 동작 무변경, `NoBuild` 에서만 달라진다.
  기존 Domain 자체 점검 **12종**(`public static TryRunSelfCheck` 전수)도 전원 PASS.
  (사본에서만 `out int _, out int _` → 이름 부여. 실제 파일은 안 건드렸다.)
- 🔴 **컴파일 검증 불가**: `BuildingPlacementUseCase.cs` · `AIOpponentController.cs` ·
  `TileOwnershipService.cs` 는 `UnityEngine` 의존이라 이 환경에서 컴파일할 수 없다.
  **Unity 에디터에서만 확인된다.** 중괄호/괄호/대괄호 균형 0(주석·문자열 스트립 후) ·
  `Application.` 0건 · raw `Debug.Log` 0건 · `Hexiege.Core` 0건까지만 확인했다.
- 실기(에디터 플레이) 미검증. 멀티 미검증.

### 범위 밖으로 남긴 것 (고치지 않고 보고만 — 규칙 6)

- `BuildingPlacementUseCase.PlaceMiningPostDirect`(`:130`)는 여전히 `MineKind == None` 만 본다.
  시작 채굴소 자동 배치 전용이라 `Blocked` 가드가 없다. 지시된 자리 목록에 없어 손대지 않았다.
- `Infrastructure/Network/NetworkBuildingController.cs:204` 주석
  「PlaceBuilding 내부에서 타일 존재·**IsWalkable**·팀 소유 검증 실행」이 이번 변경으로 낡았다.
  4개 파일 범위 밖이라 손대지 않았다.
- 지시서의 자리 표기 하나가 실제와 달랐다: 「`PlaceMiningPost`(`:250` 부근)」이라 적혀 있었으나
  실제 `PlaceMiningPost` 는 `:91~103`(변경 전 기준)이다. `:250` 부근에 있는 것은
  `CanPlaceMiningPost`(`CanPlaceBuildingType` 위임)다. 양쪽 다 조건이 적용되도록 고쳤다.

---

## 무작위 맵 3단계 C·D — 인계 통로 + 준비/투영 분리 (2026-09-09, 동작 무변경)

Plan: `_Tasks/2026-09-08/17_29_random-map-phase3-multiplayer/Plan.md` §7-C · §7-D.
**둘 다 게임 동작이 한 줄도 바뀌지 않는 변경**이다. A·B·E~I 는 이 회차 범위가 아니다.

### C — `Application/MapHandoff.cs` 신설 (순수 C#, 99행)

정적 홀더 자체의 설계·금지사항은 [architecture.md](architecture.md) 「정적 홀더 패턴」에 적었다.
여기서는 **맵 계통에서 이것이 어디에 끼는지**만 남긴다.

- 맵이 **확정되는 곳**(로비)과 **격자에 새겨지는 곳**(전투 씬) 사이에 `LoadSceneMode.Single`
  재로드가 있다. 그 사이를 건너는 유일한 통로가 이 홀더다.
- 흐름(3단계 완료 시): Infrastructure(전송) → `MapHandoff.Set` → 씬 전환 →
  `GameBootstrapper` 가 `TryTake` → `ProjectMap(prepared)`.
  **이번 회차에는 그 배선을 하지 않았다** — 홀더만 있고 `Set`/`TryTake` 호출자도 0건이다(F·I 몫).
- 함께 고친 것: `GameBootstrapper.Map.cs` 의 `_mapPreparation = prepared;` 위 주석에 있던
  「다른 코드가 `GetLastMapPreparation()` 으로 다시 읽는다」가 **사실이 아니어서** 교체했다.
  🔴 실측: `GetLastMapPreparation` 은 **선언 1건 · 호출자 0건**이고, 인계를 `MapHandoff` 가 맡으므로
  3단계가 끝나도 0건으로 남는다(Plan §5-3). 「재현하려면 seed 가 필요하다」는 취지는 살렸다.

### D — `PrepareAndProjectMap()` 을 셋으로 가름

`GameBootstrapper.Map.cs` 한 파일. **가르기만 했고 문장 순서는 그대로다.**

| 함수 | 하는 일 | 전제 |
|---|---|---|
| `PrepareAndProjectMap()` (기존 이름 · 래퍼) | `_mapPreparation`/`_mapProjection` 비우기 → 가드 → `PrepareMap()` → 실패면 return → `ProjectMap()` | — |
| `PrepareMap()` → `MapPreparationResult` | seed 생성 · 준비 · `_mapPreparation` 보관 · 규칙 12 로그 1줄. 실패면 **null 반환**(실패 로그는 안에서) | `_config != null` |
| `ProjectMap(MapPreparationResult)` | `MapProjectionUseCase.Project` · `_mapProjection` 보관 · 실패 로그 | `_grid != null` |

🔴 **가르면서 반드시 지킨 것 3가지** (다음에 이 자리를 만질 때 되풀이해서 걸릴 지점):

1. **`_mapPreparation = null; _mapProjection = null;` 두 줄은 래퍼에 남겨야 한다.**
   특히 `_mapProjection` 비우기를 `ProjectMap` 안으로 옮기면, **준비 실패로 일찍 돌아간 판에서
   그 줄이 실행되지 않아** 지난 판의 투영 결과가 남고 성·시작 채굴소가 옛 자리에 배치된다.
2. **가드 `if (_config == null || _grid == null) return;` 도 래퍼에 남겨야 한다.**
   `_config` 만 보고 `PrepareMap` 을 먼저 부르면, `_grid == null` 인 판에서 **원래는 아예 안 나가던
   준비 로그가 새로 한 줄 나간다**(규칙 12 로그가 경기당 1줄이라는 전제가 깨진다).
3. `ProjectMap` 의 인자는 `MapDefinition` 이 아니라 **`MapPreparationResult`** 다 —
   투영 실패 로그가 `BuildMapProjectionLogData(prepared)`(MapVersion/Seed/Hash)를 쓰기 때문이고,
   `MapHandoff` 가 넘겨주는 타입과도 같아 F·I 에서 그대로 이어진다.

**임시 고정 seed 분기(`CreateRootSeed()` 안 `if (IsNetworkMode()) return NetworkInterimRootSeed;`)는
그대로 살아 있다.** 멀티는 여전히 로컬 준비다 — 뒤집는 것은 I 단계다.

**[🔴 2026-09-14 correction — 위 두 줄 원문 유지. 3단계 I 에서 뒤집혔다]**
- 그 분기와 `GameBootstrapper.cs` 의 상수 `NetworkInterimRootSeed = 11UL` 는 **주석 비활성화**됐다
  (삭제가 아니다 — 되돌리기가 「주석 두 군데를 푸는 것」으로 끝나게 하려는 의도. Plan §7-I 완화 ①).
  ⚠️ 상수의 `/// <summary>` 블록까지 **통째로** 주석 처리해야 한다. 선언만 지우고 `///` 를 남기면
  「설명이 붙을 대상이 없다」로 **CS1587 경고**가 난다.
- 🔴 **이 비활성화는 동작 변경이 아니라 죽은 코드 정리다.** 멀티에서는 `CreateRootSeed()` 자체가
  불리지 않는다 — Host 는 로비(`NetworkGameManager`)에서 뽑고, Client 는 뽑지 않고 받는다.
- `CreateRootSeed()` 의 싱글 경로 본문은 `Domain/Map/MapRootSeed.Create()` 로 **옮겨졌다**(계산식 무변경).
  이유: 로비에도 같은 계산이 필요한데 복사하면 한쪽만 고쳐져 갈라진다.
- `PrepareAndProjectMap()` 에 멀티 분기가 생겼다 — 가드 **바로 뒤**에
  `if (IsNetworkMode()) { ProjectHandedOverMap(); return; }`.
  🔴 위 「가르면서 반드시 지켜야 하는 3가지」는 **그대로 유효**하다. 리셋 두 줄과 가드는
  분기보다 **앞**에 있어야 하고, 싱글 경로는 분기 아래로 **한 칸도 안 바뀐 채** 남는다.
  (`IsNetworkMode()` = `NetworkContext.IsNetworkActive` 는 부작용 없는 auto-property 읽기라
   싱글에서 false 로 즉시 빠져나간다.)
- 🔴 **`MapHandoff.TryTake` 가 비면 대체하지 않는다.** 지난 판 맵·새로 만든 맵 어느 쪽으로도 때우지
  않고 `MapPreparationFailed`(운영/Error, `Reason=MapHandoffEmpty`) 한 줄만 남기고 아무것도 새기지
  않는다. `_mapProjection` 이 null 로 남아 성·시작 채굴소 배치 가드에 걸린다.
  ⚠️ **전송 결말 키 4종을 전투 씬에서 쓰면 안 된다** — 회차당 1줄 배타성이 깨진다.

**[🔴 2026-09-29 추가 — 위 표의 `ProjectMap` 행 원문은 그대로 둔다(B-7). 반환형이 바뀌었다]**

- `ProjectMap` 의 반환형이 `void` → **`bool`** 이 됐다(성공 true / 실패 false, `GameBootstrapper.Map.cs:959`).
  규칙 M-4 후속에서 **싱글 투영 실패도 화면에 알려야** 했고, 그 판정을 **호출부 둘 중 싱글 쪽에서만**
  읽어야 했기 때문이다. 싱글 호출부는 `if (!ProjectMap(prepared))`(`:572`)로 받아 안내 통보로 간다.
- 🔴 **멀티와 공용인 함수를 「한쪽에서만 다르게」 만드는 가장 값싼 수단은 반환값이다(재사용할 것).**
  C# 은 **반환값 무시를 허용**하므로 멀티 호출부(`ProjectHandedOverMap()` 안의
  `ProjectMap(handedOver);` — `:924`)는 **본문 diff 0줄**이다. 즉 멀티 회귀 면적이 0이다.
  - `out` 인자로 두면 **호출부 둘 다** 고쳐야 한다 → 멀티에 회귀 면적이 생긴다.
  - 호출부가 상태 필드(`_mapProjection`)를 읽어 판정하는 방식은 **판정식이 두 자리로 흩어져**
    「한쪽만 고쳐진다」는 분산 함정을 새로 만든다(이 파일이 이미 여러 번 물린 모양이다).
- 🔴 위 「가르면서 반드시 지킨 것 3가지」는 **그대로 유효하다** — 리셋 두 줄과 가드는 여전히 래퍼에
  있고, 인자도 여전히 `MapPreparationResult` 다. 늘어난 것은 반환값뿐이다.
- 이 반환값을 쓰는 화면 쪽 계약(「깃발만 세우고 반환 후에 켠다」)과 강제 실패 수단은
  [ui-system.md](ui-system.md) 「규칙 M-4」 절 · [network-infra.md](network-infra.md)
  「강제 실패 플래그 ⑥」 절에 있다.

### 검증 (2026-09-09) — 실제로 돌린 것과 못 한 것

- ✅ **실제 컴파일·실행**: `MapHandoff.cs` 를 `mcs` 로 단독 빌드(스텁 `MapPreparationResult` 1개만
  곁들임) 후 `mono` 실행 — 초기 false / `Set`→1회째 true / **2회째 false(읽고 비운다)** /
  `Clear` 후 false / `Clear` 뒤 재`Set` 정상 = **5개 단정 전원 PASS**.
- ✅ **회귀**: Domain 자체 점검 **12종 전원 PASS**(`Domain/Map/**` + `Domain/Hex/*` + `TeamId.cs`).
  Domain 은 이번에 한 줄도 안 건드렸으므로 기대대로 무변화.
  (사본에서만 `MapDefinitionValidator.cs:917` 의 `out int _, out int _` 를 이름 부여로 우회 —
  mcs 6.8 의 가짜 CS0128. 실제 파일은 안 건드렸다.)
- 🔴 **컴파일 검증 불가**: `GameBootstrapper.Map.cs` 는 `UnityEngine` 의존이라 이 환경에서
  빌드할 수 없다. **컴파일 통과를 주장하면 안 된다.** 확인한 것은 중괄호 균형(주석·문자열 스트립 후
  23/23) · `Application.` 직접 참조 0건 · raw `Debug.Log` 0건 · 문장 순서 대조뿐.
- 실기(에디터 플레이) 미검증. 멀티 미검증.

---

## 맵 준비 조정자 주석 전수 판정 회차 (2026-10-05)

대상은 `Assets/_Project/Scripts/Application/UseCases/MapPreparationUseCase.cs` 한 파일
(1,074행 중 주석 430행, 행말 꼬리주석은 0건). 사실 주장 109자리를 하나씩 실측해 9자리가 거짓이었다.
동작 코드는 0줄 바꿨고 주석만 고쳤다.

### (1) 🔴 이 파일에서 거짓이 가장 많이 나온 자리 = 「폐기된 기능을 지운 뒤 남은 주변 설명」

테스트 모드 삭제 회차는 **지운 자리마다 제거 기록 블록을 정확하게** 남겼다. 거짓은 그 블록이 아니라
**같은 문단의 다른 문장**에 있었다 — 클래스 요약이 아직 설정 파일을 권위로 적고 있었고, 규칙 문서는
그 권위 조항 자체를 같은 날 삭제했다. **지운 기능의 기록을 쓸 때는 그 기능을 전제로 쓰인 주변 문장까지
같은 회차에 다시 읽는다**(색인의 2026-10-05 「갱신 블록 바로 옆」 교훈과 같은 모양, 다른 파일에서 재현).

### (2) 🔴 「단계 N 의 몫이다」로 미래를 가리키는 주석은 그 단계가 끝나면 두 갈래로 갈린다

로그 키 추가와 맵 전송은 둘 다 끝났는데, 이 파일의 주석 중 **역할 분담을 적은 것은 여전히 참**이고
(실제로 그 단계가 그 일을 했다) **「아직 그쪽 범위다」로 현재를 적은 것은 거짓**이 됐다.
판정할 때 이 둘을 가르지 않으면 참인 설계 기록까지 지우는 과잉 수정이 된다.

### (3) 🔴 enum 멤버 번호가 로그에 남는다는 통념 — 실측하면 이름이 남는다

내부 error code 를 로그 필드로 조립하는 자리가 두 곳 있는데, 둘 다 enum 값을 문자열에 그대로
이어 붙인다. C# 은 그때 **멤버 이름**을 쓴다. 그래서 「번호를 바꾸지 말라」는 경고는 보호 대상을
잘못 지목한 것이고, 실제로 로그 대조를 끊는 변경은 **이름 변경**이다.
⚠️ 같은 이름의 다른 enum(전송 쪽)은 RPC 인자로 정수 변환해 넘기므로 **그쪽은 번호가 계약이다.**
두 enum 을 묶어 생각하면 반대로 판단하게 된다.

### (4) 🔴 「1 이상」 같은 하한 단정은 생산자가 늘면 깨진다

생성 시도 횟수 프로퍼티는 Host 의 준비 흐름에서는 1 이상이지만, **멀티 Client 쪽 결과를 만드는
자리는 맵을 생성하지 않으므로 0 을 채워 넣는다.** 결과 타입의 생성자를 흐름 바깥에서 부르는 자리가
생기면 그 타입의 값 범위 주석은 전부 다시 봐야 한다 — 이 파일에서는 그런 외부 생성자 호출이 둘 있었다.

### (5) ✅ 이 파일은 Unity 없이 실제로 컴파일·실행된다 — 판정 수단으로 쓸 수 있다

`Domain/Map/**` + `Domain/Map/Generators/*` + `Domain/Hex/*` + `Domain/Common/TeamId.cs` +
`Application/Interfaces/IMapFallbackTemplateSource.cs` + 이 파일을 `mcs -langversion:latest` 로
묶어 빌드하고 `mono` 로 자기 검증을 돌렸다 — **PASS**. 그 한 번의 실행이 고정 기대값 3개 ·
결정성 · 여러 seed 범위 검사 · 5개 유형 폴백 경로 · 템플릿 바이트 일치를 **한꺼번에 참으로 확정**해 줬다.
🔴 **주석 판정에서 가장 값싼 수단이 이것이다** — 코드를 읽어 추론하는 것보다 빠르고 추정이 섞이지 않는다.
⚠️ 사본에서 검증기 파일의 이름 없는 버림 변수 두 개에 이름을 붙여야 빌드된다(mcs 6.8 의 가짜 중복 선언).
**실제 파일은 건드리지 않는다.** 위 「`MapHandoff`」 절에 적힌 그 우회가 가리키는 행 번호는 지금과 다르다 —
행 번호 대신 **그 판정문의 모양**으로 찾는다.

### (6) 🔴 에디터 전용 자기 검증 진입점은 이 프로젝트에서 한 번도 불린 적이 없다

조건부 컴파일 특성이 붙은 자기 검증 진입점이 맵 계통에 열세 개 있는데 **호출처가 전부 0건**이다.
즉 「에디터에서 자동으로 돌아 사양을 지켜 준다」는 전제가 성립하지 않는다. 사양을 실제로 지키려면
부르는 자리를 만들어야 하고, 그 전까지는 위 (5) 처럼 **사람이 손으로 돌리는 것이 유일한 실행 경로**다.
(코드 수정은 사용자 승인 사항이라 이번에는 주석에 사실만 적어 두었다.)

## Blocked-start egress tie-break = destination-relative direction rank (2026-12-21)

- Since `57268087` (team symmetry), `UnitMovementUseCase.TryBuildBlockedStartEgressPath` (and the rejoin candidate sort in the same file) break equal-length ties by `HexDirectionExtensions.DirectionRankToward(start, destination, dir)`, not by smaller Q→R. Order is NE→E→SE→SW→W→NW when the destination is north (smaller R) or same-row east, and the 180°-rotated order SW→W→NW→NE→E→SE otherwise. Q→R favoured one marching direction (team bias on a 180°-symmetric map).
- Suite B3 (`RunUnitActionSelfValidation.cs` `ValidateB3BlockedAuthoritativeStartEgressPathfinding`): start (1,0) → dest (2,1) expects (2,0) (E rank 4 beats SE rank 5); added a 180° pair (p → (3,1) − p, all inside the 5×5 FlatTop grid) that must pick (1,1) = rotation of (2,0). Detection checked in a scratch copy: reverting only the egress tie-break to Q→R makes both layouts pick (1,1) and the pair FAILs ("180°-rotated … original (1,0)→(1,1)→(2,1), rotated (2,1)→(1,1)→(1,0)").
- Lesson: a single-layout tie-break test cannot detect team bias — pair each asymmetric fixture with its 180°-rotated twin and compare the rotated winner.

## Building claim skips blocked tiles — Red side bias (2026-12-22)

- `BuildingPlacementUseCase.ClaimAdjacentTiles` now does `if (!neighbor.AcceptsCapture) continue;` (`0014085f`). The guard existed only in `TileOwnershipService` (unit capture); the building path was missed. Any new code that calls `SetOwner` for a claim needs the same check.
- Why it favoured Red: on the 11×21 map, 6 tiles have no 180° partner, are always blocked, and all sit behind the Red castle. A Red building at (5,0) claimed (4,0) and (6,0) = +2 permanent tiles; Blue has no equivalent spot. Tiles owned = population cap, and decide the 12-minute judgment.
- Side effects: buildings next to blocked tiles give less population; a mining post can no longer be placed where the only friendly neighbour was a claimed blocked tile. Start tiles stay 12/12. Host and Client share the path.
- How it was isolated: per-source tile counters plus a harness-only switch that disabled just this claim; the gap vanished with the switch on. All diagnostics were removed with the fix. Task: `_Tasks/2026-12-22/10_24_balancing-red-bias-diag/` (Research §7, Plan §11). Device and multiplayer unverified.

<a id="capturable-tile-count-2026-12-27"></a>
## Capturable tile count (2026-12-27)

- The 70 % verdict, the sudden-death gauge and the balancing harness all divide by `HexGrid.CountCapturableTiles()` (`HexTile.AcceptsCapture`: neutral tiles in, blocked tiles out). It was `Tiles.Count`, which included blocked tiles. Never go back to `Tiles.Count`: the gauge pin and the verdict would disagree.
- It is counted on every call on purpose. Terrain is projected after the grid is created, so a value cached at creation is wrong. If it is ever cached, recount when terrain changes.
- `BalancingHarness` `TotalTiles` now means capturable tiles, but the neutral count still includes blocked tiles, so Blue + Red + Neutral can exceed `TotalTiles`.
- Checked on two phones: 231 tiles, 60 blocked, 171 capturable, win at 120. Record: `Assets/_Project/Docs/_Tasks/2026-12-27/02_21_rematch-verdict-cleanup/Plan.md` 3, 7-3.
