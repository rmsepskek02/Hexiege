# VFX / SFX 에셋 목록

> **목적·답하는 질문:** 어떤 VFX/SFX가 제작·선택·연결됐고 어떤 시각·청각 수용과 제작 잔여가 남았는지 찾는 목록이다.
> **포함:** 실제 선택 프리팹·preset 연결, 제작·자동 검증·실기 수용의 구분, 미제작·보류·교체 대상과 짧은 근거 포인터를 담는다. 파일 존재나 자동 PASS만으로 실기 수용을 확정하지 않는다.
> **제외·담당 문서:** 제작 방법·배선 조건은 [VFXSFXGuide](VFXSFXGuide.md), 지원 스킬 VFX의 연출 기획·크기 규격 적용·만드는 순서는 [스킬 VFX 기획](SkillVFXDesign.md), 유닛별 구조 이행·개별 테스트 수용은 [전투 감사표](UnitCombatAssetMatrix.md), 수치는 [StatsReference](../StatsReference.md)가 담당한다. 해시 목록·컴파일·빌드 클릭·긴 경기 관측은 Task/History에 둔다.
> **권위원본·주요 참조:** 효과 에셋의 현황 목록이며 실제 파일·Inspector의 Config/preset 연결을 우선 대조한다. 피해·힐·동기화 규범은 [유닛 규칙](../GameSystemRules/GameSystemRules_Units.md)과 [전투 동기화 규칙](../GameSystemRules/GameSystemRules_UnitCombatSynchronization.md)을 따른다.
> **갱신 조건·방법:** 제작·실제 연결·선정·사용자 수용 또는 보류 결정이 바뀌면 해당 행과 잔여 요약을 제자리 수정한다. 이전 미연결·대기 문단을 현행 설명 옆에 누적하지 않고 근거를 이력으로 연결한다.

- HumanTower는 별도 preset의 prefab 참조를 actual Assault VFX로 교체했다. Tank/CannonCart는 actual Tank를 유지한다. *(2026-10-21 갱신: 서버 권위 투사체 단계 C `b819dc51`부터 HumanTower는 이 발사 VFX를 포구에서 내고 CannonCart의 tracer·착탄 preset으로 포탄을 날린다 — 사용자 「테스트 완료 · 육안상 특별한 문제 없음」, 아래 「건물 공격 이펙트」. 종전 끝 문장 「Human-only 변경의 정적 검증과 이전 세대 native PASS는 구분하며 새 native/실기 시각 수용은 미확인이다.」는 2026-10-10 연결 단계의 경계다)*
- **서버 권위 투사체(2026-10-20~28 — 전 대상 이행 · 사용자 테스트 PASS, 마무리 정리 P5 완료 · 사용자 테스트 PASS(2026-10-28), EagleArcher 화살 출발점 = 손 화살(수정안 C `5510b175`, 사용자 테스트 PASS 2026-10-28) · 2026-10-28 20차 갱신, 직전 「2026-10-20~27 — … P5 … 사용자 테스트 PASS(2026-10-28)」; 2026-10-28 갱신, 직전 「… 마무리 정리 P5 코드 완료 · 사용자 확인 대기」; 2026-10-27 갱신, 종전 「2026-10-20~, 진행 중」):** StreamSpirit · Tank · CannonCart · InfernoSpirit · FoxMagician · EagleArcher · MushroomBomber · 인간 대포 타워는 tracer를 서버 발사 기록으로 날리고(Homing) 착탄 VFX를 서버 착탄 시각·대상 표면 지점에서 재생한다. 비행 속도는 서버 설정 `ProjectileConfig.asset`이 정하며 서버 경로에서는 tracer 프리팹의 `_speed`를 쓰지 않는다(`TracerProjectile.cs` 서버 경로 주석). EagleArcher는 팀별 화살 tracer 2종(아래 「유닛 공격 이펙트」 표, 착탄 이펙트 없음), MushroomBomber는 옛 서버 writer 스냅샷 대신 이 경로로 포자 tracer · 착탄을 낸다. *(2026-10-27 갱신: 단계 E `5b8fb82e` · 에셋 `be9b6e1a`로 Eagle · Mushroom 이행, 사용자 테스트 PASS — [Research 19절](../_Tasks/2026-10-19/13_30_server-authoritative-projectile/Research.md#19-stage-e-field-check-20261027). 종전 「EagleArcher · MushroomBomber는 미이행이다.」)* *(2026-10-26 갱신: 단계 D `a0a23423`로 Inferno · Fox 이행 — 종전 「InfernoSpirit · FoxMagician은 단계 D 구현 진행 중(미완료)이라 아직 R5 임시 연결(트레이서 도착 지점 착탄)」. D-2 `fb77548c`에서 `vfx_infernospirit_impact` · `vfx_foxmagician_impact`의 Velocity 커브 축별 모드를 맞춰 기기 파티클 오류 0건 — [Research 17-7](../_Tasks/2026-10-19/13_30_server-authoritative-projectile/Research.md#17-7-particle-error))* 근거: [서버 권위 투사체 Research 15절](../_Tasks/2026-10-19/13_30_server-authoritative-projectile/Research.md#15-stage-c-human-cannon-tower-check-20261021) · [16절](../_Tasks/2026-10-19/13_30_server-authoritative-projectile/Research.md#16-stage-d-charge-unit-check-20261026)
- Mushroom/Bloom/Inferno burn 새 VFX와 RuneSpire 타워 번개는 연결된 상태로 시각 후속이 남는다. 상태 이펙트(화상·독·힐)의 대상 유닛 크기 맞춤, RuneSpire 번개의 원래 맞은 유닛 끝점 추적·크리스털→가슴 조준, 차지 VFX의 시전자 사망 정지는 2026-10-13 구현됐다([Plan](../_Tasks/2026-10-13/13_53_vfx-code-followups/Plan.md)). 차지 정지·크리스털 시작점·Bloom 힐(PS 4개) 재생·살아 있는 대상의 번개 가슴 높이 조준은 사용자 확인 PASS이고, 측정 도구 스케일 버그 수정(재작업 R3)·재측정 뒤 상태 이펙트 크기·높이는 프리셋 값으로 의도대로 조정된다(값 미세 조정은 사용자가 계속 — 데이터 작업). 맞는 순간 대상이 죽을 때의 번개 끝점(가슴 높이 0.6m 고정)도 고쳐져 사용자 테스트 PASS다(2026-11-10, [Task Plan 12절](../_Tasks/2026-11-09/19_52_runespire-bolt-death-endpoint/Plan.md#12-implementation-and-user-test)). *(2026-11-10 갱신 — 종전 「⚠️ OPEN: 맞는 순간 대상이 죽으면 번개 끝점이 살짝 어긋난다(원인 미검증, Research 10-4)」)* Tank/Cannon 간헐 diagnostics는 보류다. *(2026-10-15 갱신: 종전 「R3 수정·재측정 전이라 상태 이펙트 크기와 번개 가슴 높이의 시각 수용은 미판정」은 3차 실기로 해소)* 최신 Inferno 타격 수치는 [StatsReference](../StatsReference.md)를 따른다. *(2026-10-13 갱신: 종전 「Inferno burn fitting·Spirit 원래 대상 endpoint … 보류」는 위 구현으로 해소)*

현재 연결의 작업 근거는 [Mushroom·Inferno·타워 연결](../_Tasks/2026-10-10/00_19_inferno-burn-and-race-tower-vfx-connection/Research.md)과 [Bloom VFX 연결](../_Tasks/2026-10-08/17_09_bloomfairy-heal-vfx-naming/Research.md)이다. 개별 사용자 수용과 이후 관측 범위는 [전투 감사표](UnitCombatAssetMatrix.md)에서 확인한다.

날짜별 인계와 이전 계약 원문: [상세 이력](../History/ImplementationVerificationHistory.md#vfx-list-handoff).

## Ⅰ. VFX (시각 이펙트)


<a id="2026-10-10-현재-source-freeze--정적native수용-경계"></a>
<a id="2026-10-10-확정-연결-계약과-진행-단계"></a>

현재 제작·연결·수용은 아래 표에서 확인하며 source inventory·동결·과거 진행 단계는 [source freeze 이력](../History/ImplementationVerificationHistory.md#vfx-list-source-freeze)과 [과거 계약](../History/ImplementationVerificationHistory.md#vfx-list-contract-history)에 둔다.

### 1. 제작 및 수용 상태

> 프리팹 실물은 존재한다. **제작됨 / 게임 연결됨 / 자동 검증 / 실기·visual 수용**은 별도 상태이며, 제작 완료를 게임 전체 PASS로 취급하지 않는다. 아래 목록의 행별 상태를 따른다.
> 현재 Mushroom tracer/impact/poison·Inferno burn·RuneSpire는 연결 구현됐으며(2026-10-13 실측으로 프리팹 → preset → 설정 자산 연결 확인 — 아래 「신규 프리팹 연결 실측 (2026-10-13 현행)」) 시각·실기 수용은 행별로 별도다. Bloom의 실제 양 peer 재생 관측은 전체 Client HP/text·픽셀 수용을 뜻하지 않는다. 과거 GUID 참조0·미연결/검증 대기 표시(2026-10-09 시점 값)는 [당시 요약](../History/ImplementationVerificationHistory.md#role-maintenance-20261016-assets-vfx-01) 및 아래 이력 포인터로 구분한다.

---

### 2. VFX 목록 — 제작·연결 상태 및 제작 예정

#### 유닛 공격 이펙트

> **2026-10-14 실측 연결 상태(프리팹 → 프리셋 → `UnitEffectConfig` 2단계 GUID 참조로 확인):** 공격 VFX가 실제로 연결된 유닛은 Pistoleer·Assault·Sniper(셋 다 `vfx_pistoleer_attack`), Tank·CannonCart(`vfx_tank_attack`), InfernoSpirit·FoxMagician(각 `_charge` + tracer·impact — Fox tracer·impact는 2026-10-19 연결), QuakeSpirit·StreamSpirit·TorrentSpirit, MushroomBomber(tracer·impact)뿐이다. *(2026-10-21 추가 — 2026-10-21 GUID 재확인: StreamSpirit은 attack 외에 tracer `vfx_streamspirit_tracer`·impact `vfx_streamspirit_impact`, Tank·CannonCart는 tracer `vfx_cannon_tracer`·impact `vfx_cannon_impact`도 연결돼 있다 — 각 행 비고)* 나머지 행(LittleKnight·SpearMan·BattleAxe·EmberSpirit·FlameSpirit·DustSpirit·BoulderSpirit·TideSpirit·BearGuard·LionKnight·RhinoBreaker·EagleArcher·RabbitTrickster)은 그 파일명의 프리팹이 없고 attackPreset도 비어 있는 행이며, **별도 VFX를 사용하지 않는다(2026-12-13 사용자 결정 — 근접공격이거나 별도 투사체가 있는 유닛)**. 옛 미사용 프리팹 `vfx_cannon_attack.prefab`(참조 0건)은 2026-10-19 사용자 결정으로 삭제했다(`344dfa42`, 같은 커밋에서 참조 0건인 이전 버전 재질·텍스처 `Mat_VFX_BloomRing`·`Mat_VFX_SporeRing`·`Mat_VFX_QuakeDust`·`Mat_VFX_GroundCracks`·`Mat_VFX_WaterRipple`과 각 `.png`도 삭제). 연결은 시각 수용과 별개다.

| 종족 | 유닛명 | 파일명 | 비고 |
|------|--------|--------|------|
| Human | Pistoleer | `vfx_pistoleer_attack.prefab` | 권총 발사. *(2026-10-14 실측: 게임 연결됨 — `EffectPreset_Pistoleer_Attack` → `UnitEffectConfig` attackPreset. 같은 프리팹을 Assault·Sniper·Human 타워도 쓴다)* |
| Human | Assault | `vfx_assault_attack.prefab` | 돌격소총 연사. *(2026-10-14 실측: 이 이름의 프리팹은 없다. 실제 연결은 Pistoleer와 공유하는 `vfx_pistoleer_attack.prefab` — `EffectPreset_Pistoleer_Attack` → `UnitEffectConfig` attackPreset)* |
| Human | Sniper | `vfx_sniper_attack.prefab` | 저격 발사. *(2026-10-14 실측: 이 이름의 프리팹은 없다. 실제 연결은 Pistoleer와 공유하는 `vfx_pistoleer_attack.prefab` — `EffectPreset_Pistoleer_Attack` → `UnitEffectConfig` attackPreset)* |
| Human | LittleKnight | `vfx_littleknight_attack.prefab` | 검 베기 — **별도 VFX 사용 안 함(2026-12-13 결정)** |
| Human | SpearMan | `vfx_spearman_attack.prefab` | 창 찌르기 — **별도 VFX 사용 안 함(2026-12-13 결정)** |
| Human | BattleAxe | `vfx_battleaxe_attack.prefab` | 도끼 내려치기 — **별도 VFX 사용 안 함(2026-12-13 결정)** |
| Human | Tank | `vfx_tank_attack.prefab` | shared Cannon preset의 actual prefab 연결(2026-10-14 실측: `EffectPreset_Cannon_Attack` → `UnitEffectConfig` Tank attackPreset. 같은 preset을 CannonCart도 쓴다). **포탄 tracer `vfx_cannon_tracer.prefab`(`EffectPreset_Cannon_Tracer` → tracerPreset)·착탄 `vfx_cannon_impact.prefab`(`EffectPreset_Cannon_Impact` → impactPreset) 연결, hitPreset은 비움**(2026-10-21 GUID 확인 — 착탄 preset을 맞은 유닛 종류로 고르는 hitPreset에 두었던 것은 `bafb2a7e`에서 다시 비움). 서버 권위 투사체 단계 B `639ac1aa`부터 서버 발사 기록·착탄 시각에 재생, 사용자 육안 확인·실기 로그 scoped([Research 13·14절](../_Tasks/2026-10-19/13_30_server-authoritative-projectile/Research.md#14-stage-b2-kill-shot-number-check-20261021)). 개별 테스트 완료·간헐 VFX 및 세부 diagnostics 보류; 시각 후속과 전체 이행은 별도. [근거](../History/ImplementationVerificationHistory.md#role-maintenance-20261016-assets-vfx-03) |
| Human | CannonCart | `vfx_tank_attack.prefab` | Tank와 actual prefab 공유(`EffectPreset_Cannon_Attack` → `vfx_tank_attack.prefab`, `UnitEffectConfig` CannonCart attackPreset). 포탄 tracer·착탄도 Tank와 같은 `EffectPreset_Cannon_Tracer`·`EffectPreset_Cannon_Impact`(hitPreset 비움, 서버 투사체 단계 B — Tank 행, 2026-10-21 추가). HumanTower는 별도 actual Assault 적용(`EffectPreset_HumanAutoTower_Attack` → `vfx_pistoleer_attack.prefab`, 아래 「건물 공격 이펙트」). 간헐 VFX 후속 보류. *(2026-10-14 정정, 2026-10-19 병합 반영: 종전 「기존 `vfx_cannoncart_attack.prefab`은 제작/존재 이력이며 현재 미선택」은 사실이 아니다 — 저장소에 그 이름의 파일은 없고, 당시 남아 있던 옛 프리팹은 `Prefabs/VFX/Units/vfx_cannon_attack.prefab`이었고 어느 preset·config·코드에서도 참조되지 않아(미사용) **2026-10-19 삭제(`344dfa42`)**)* [근거](../History/ImplementationVerificationHistory.md#role-maintenance-20261016-assets-vfx-03) |
| Spirit | EmberSpirit | `vfx_emberspirit_attack.prefab` | 불 오브 발사 — **별도 VFX 사용 안 함(2026-12-13 결정)** |
| Spirit | FlameSpirit | `vfx_flamespirit_attack.prefab` | 화염 방출 — **별도 VFX 사용 안 함(2026-12-13 결정)** |
| Spirit | InfernoSpirit | `vfx_infernospirit_attack.prefab` | 인페르노 폭발. *(2026-10-13 실측: 실제 연결된 공격 VFX는 이 이름이 아니라 `vfx_infernospirit_charge.prefab`(차지, `EffectPreset_InfernoSpirit_Attack` → `UnitEffectConfig` attackPreset). 이 preset은 「Stop When Caster Dies」가 켜져 시전자 사망·제거 시 즉시 정지 — 사용자 확인 PASS 2026-10-13. 화상 상태 이펙트는 아래 「유닛 특수 효과 이펙트」)* 화염구 tracer `vfx_infernospirit_tracer.prefab`(`EffectPreset_InfernoSpirit_Tracer` → tracerPreset)·착탄 `vfx_infernospirit_impact.prefab`(`EffectPreset_InfernoSpirit_Impact` → impactPreset) 연결됨(사용자 커밋 `35150e8f`). **차지 → 발사 시점(2026-10-19):** 차지는 `OnAttackCharge` 0.1667초에 켜져 1.3333초 동안 커지다 발사 순간 끝나고, 화염구·공격 SFX는 `OnAttackHit` 1.5초(규칙: [유닛 규칙 17](../GameSystemRules/GameSystemRules_Units.md) 「차지 유닛 typed marker 계약」). 불티 레이어(tracer `Ember_Trail`·impact `Embers`) 재질은 초록빛 제거를 위해 `Mat_VFX_GlowAdditive`로 교체. **싱글·멀티 VFX 재생 사용자 시각 확인 2026-10-19**(로그 기반 검증 없음) — [근거](../_Tasks/2026-10-19/11_09_charge-unit-launch-timing/Research.md#9-implementation-result). 서버 권위 투사체 이행은 단계 D `a0a23423` · D-2 `fb77548c`로 완료 — 사용자 테스트 PASS(2026-10-27, [Research 17-4](../_Tasks/2026-10-19/13_30_server-authoritative-projectile/Research.md#17-4-conclusion)). *(2026-10-27 갱신 — 종전 「서버 권위 투사체 이행은 단계 D 구현 진행 중 — 미완료(2026-10-21)」)* |
| Spirit | DustSpirit | `vfx_dustspirit_attack.prefab` | 흙먼지 공격 — **별도 VFX 사용 안 함(2026-12-13 결정)** |
| Spirit | BoulderSpirit | `vfx_boulderspirit_attack.prefab` | 바위 투척 — **별도 VFX 사용 안 함(2026-12-13 결정)** |
| Spirit | QuakeSpirit | `vfx_quakespirit_attack.prefab` | 지진 광역 — 6갈래 바닥 균열(`vfx_hex_fissures.png`) · 흙먼지 퍼프(공용 `Mat_VFX_Smoke`) · 흙줄기·흙알갱이·돌 파편 · 중심 섬광, 1회성 약 1초. 게임 연결됨 — 기존 `EffectPreset_QuakeSpirit_Attack` → `UnitEffectConfig` attackPreset(위치 보정 (0, 0.05, 0.5)), 공격 방향을 따라 회전. **재제작 사용자 승인 2026-10-19.** 보이는 범위(중심에서 약 1.6, 맞은 칸 + 이웃 6칸 바깥 가장자리 약 1.3 너머)가 피해 반경 1.0([Stats](../StatsReference.md))보다 넓은 것은 사용자가 고른 표현이다. 재작업 중 만든 `Mat_VFX_QuakeDust`·`Mat_VFX_GroundCracks`(와 각 텍스처)는 미사용이라 2026-10-19 삭제했다(`344dfa42`). [근거](../_Tasks/2026-10-13/13_53_vfx-code-followups/Research.md#13-quakespirit-attack-vfx-rework) *(2026-10-19 갱신: 종전 비고 「지진 광역. 2026-10-14 실측: 게임 연결됨」은 재제작 전 프리팹 기준)* |
| Spirit | TideSpirit | `vfx_tidespirit_attack.prefab` | 물 튀김 — **별도 VFX 사용 안 함(2026-12-13 결정)** |
| Spirit | StreamSpirit | `vfx_streamspirit_attack.prefab` | 물줄기. *(2026-10-14 실측: 게임 연결됨 — `EffectPreset_StreamSpirit_Attack` → `UnitEffectConfig` attackPreset)* 물폭탄 tracer `vfx_streamspirit_tracer.prefab`(`EffectPreset_StreamSpirit_Tracer` → tracerPreset)·착탄 `vfx_streamspirit_impact.prefab`(`EffectPreset_StreamSpirit_Hit` → **impactPreset**, hitPreset 비움) 연결 — 프리팹은 사용자 커밋 `bb5132ce`(2026-10-19). 서버 권위 투사체 단계 A `d09cc4a9`부터 서버 발사 기록·착탄 시각에 재생, 멀티 육안 「유닛을 잘 따라감」([Research 12절](../_Tasks/2026-10-19/13_30_server-authoritative-projectile/Research.md#12-stage-a-field-log-analysis-20261020)). preset 이름은 `_Hit`이지만 꽂힌 칸은 impactPreset이다(2026-10-21 GUID 확인). 착탄 프리팹 크기 키우기는 제안만 했다(적용 여부 사용자 — [R5 Research 15-3](../_Tasks/2026-10-13/13_53_vfx-code-followups/Research.md#15-r5-interim-impact-hookup)). *(2026-10-21 추가)* |
| Spirit | TorrentSpirit | `vfx_torrentspirit_attack.prefab` | 급류. *(2026-10-14 실측: 게임 연결됨 — `EffectPreset_TorrentSpirit_Attack` → `UnitEffectConfig` attackPreset)* |
| Transcendence | FoxMagician | `vfx_foxmagician_attack.prefab` | 마법 섬광. *(2026-10-13 실측: 실제 연결된 공격 VFX는 이 이름이 아니라 `vfx_foxmagician_charge.prefab`(차지, `EffectPreset_FoxMagician_Attack` → `UnitEffectConfig` attackPreset). 이 preset은 「Stop When Caster Dies」가 켜져 시전자 사망·제거 시 즉시 정지 — 사용자 확인 PASS 2026-10-13)* 마법탄 tracer `vfx_foxmagician_tracer.prefab`(`EffectPreset_FoxMagician_Tracer` → tracerPreset)·착탄 `vfx_foxmagician_impact.prefab`(`EffectPreset_FoxMagician_Impact` → impactPreset) **연결 2026-10-19**(프리팹·preset은 사용자 커밋 `683e1566`). **차지 → 발사 시점:** 차지는 `OnAttackCharge` 1.0초에 켜져 1.8333초 동안 커지다 발사 순간 끝나고, 마법탄·공격 SFX는 `OnAttackHit` 2.8333초. **싱글·멀티 VFX 재생 사용자 시각 확인 2026-10-19**(로그 기반 검증 없음). 착탄 VFX는 단계 D `a0a23423`부터 서버 착탄 시각 · 대상 표면 지점에서 재생되고 피해도 서버 착탄 시각에 들어간다(위 「서버 권위 투사체」 항목 · `GameSystemRules_Units.md` 규칙 19) — 단계 D · D-2 사용자 테스트 PASS(2026-10-27, [Research 17-4](../_Tasks/2026-10-19/13_30_server-authoritative-projectile/Research.md#17-4-conclusion)). *(2026-10-27 갱신 — 종전 「착탄 VFX는 R5 임시 동작대로 도착 지점에서 터지고, 피해 숫자는 규칙 19대로 즉시 떠 투사체 도착보다 먼저 보일 수 있다(서버 투사체 C 방식에서 다룸 — 단계 D 구현 진행 중, 미완료 2026-10-21).」)* tracer·impact의 `Sparkles` 레이어는 청록 텍스처 재질 `Mat_VFX_SharpSpark` 그대로다(사용자는 Inferno만 교체 지시). [근거](../_Tasks/2026-10-19/11_09_charge-unit-launch-timing/Research.md#9-implementation-result) |
| Transcendence | BearGuard | `vfx_bearguard_attack.prefab` | 강타 — **별도 VFX 사용 안 함(2026-12-13 결정)** |
| Transcendence | LionKnight | `vfx_lionknight_attack.prefab` | 발톱 베기 — **별도 VFX 사용 안 함(2026-12-13 결정)** |
| Transcendence | RhinoBreaker | `vfx_rhinobreaker_attack.prefab` | 돌진 충격파 — **별도 VFX 사용 안 함(2026-12-13 결정)** |
| Transcendence | EagleArcher | `vfx_eaglearcher_attack.prefab` | 화살 발사 — **별도 VFX 사용 안 함(2026-12-13 결정)** |
| Transcendence | EagleArcher | `vfx_eaglearcher_tracer_blue.prefab` | **Blue 팀 화살 tracer** *(2026-10-27 추가)*. 유닛 프리팹 자식 `EagleArrow`의 메시 · 머티리얼(`mat_eaglearrow_blue`)을 복사한 메시 tracer — 1회성 메뉴 `Hexiege/Effects/Setup/Create EagleArcher Arrow Tracers` 사용자 실행 산출물(커밋 `be9b6e1a` — 스크립트는 사용자 지시로 퇴역, 다시 만들려면 새로 작성). 연결: `EffectPreset_EagleArcher_Tracer_Blue` → `UnitEffectConfig` type 24 **tracerPreset**(기본). 착탄 이펙트 없음(사용자 결정 U-10 — impactPreset 빈칸). 서버 권위 투사체 단계 E `5b8fb82e`부터 서버 발사 기록으로 날아가며 사용자 테스트 PASS(2026-10-27). 대상에 약간 못 미쳐 사라지던 문제는 자식 `Arrow` z −0.1794 → −0.08(`33ce4257`, Red 프리팹도 같음) 뒤 사용자 테스트 PASS(2026-10-27) *(2026-10-27 갱신 — 종전 「🔶 대상에 약간 못 미쳐 사라짐 — 도달 거리 후속 진행 중」)*. **출발점:** 유닛 프리팹(Blue · Red) 손 화살 `EagleArrow` 아래 빈 자식 `ArrowLaunchPoint`(손 화살 중심에서 화살촉 쪽 0.08 m = 이 tracer의 `Arrow` z 오프셋 — 첫 프레임에 손 화살과 겹침)를 `UnitView._vfxSpawnPoint`로 연결(수정안 C `5510b175`, 사용자 테스트 PASS 2026-10-28). 끝점 높이는 그대로 — 후속 R-A2는 진행 안 함 — 사용자 결정, 현재 상태 유지로 종결([Plan 12-8](../_Tasks/2026-10-19/13_30_server-authoritative-projectile/Plan.md#12-8-closing-decisions)) *(2026-10-28 추가 — 종전 출발점은 유닛 발밑)* *(2026-10-28 갱신 — 직전 「(R-A2 기록만)」)*. [근거](../_Tasks/2026-10-19/13_30_server-authoritative-projectile/Research.md#19-3-asset-setup) · [도달 거리](../_Tasks/2026-10-19/13_30_server-authoritative-projectile/Research.md#19-10-arrow-reach-followup) |
| Transcendence | EagleArcher | `vfx_eaglearcher_tracer_red.prefab` | **Red 팀 화살 tracer** *(2026-10-27 추가)*. Blue와 같은 방법, 머티리얼 `mat_eaglearrow_red`. 연결: `EffectPreset_EagleArcher_Tracer_Red` → `UnitEffectConfig` type 24 **redTeamTracerPreset**(Red 팀 공격자만 — `UnitEffectConfig.GetTracer(type, team)`, 이 칸이 빈 유닛은 기본 tracerPreset). 나머지는 Blue 행과 같다. [근거](../_Tasks/2026-10-19/13_30_server-authoritative-projectile/Research.md#19-3-asset-setup) |
| Transcendence | RabbitTrickster | `vfx_rabbittrickster_attack.prefab` | 단검 베기 — **별도 VFX 사용 안 함(2026-12-13 결정)** |
| Transcendence | MushroomBomber | `vfx_mushroombomber_tracer.prefab` | 연결 구현됨(2026-10-13 실측: `EffectPreset_MushroomBomber_Tracer` → `UnitEffectConfig` tracerPreset). 비행 동안 루프 재생하는 포자 폭탄. *(2026-10-27 갱신: 서버 권위 투사체 단계 E `5b8fb82e`부터 서버 발사 기록으로 날아가고 착탄은 서버 착탄 시각 · 표면 지점이며, 옛 서버 writer 스냅샷 발행은 꺼졌다 — 사용자 테스트 PASS. 종전 「서버가 확정한 공격 표현 스냅샷이 남은 비행 트레이서와 착탄을 함께 소유한다(10-10 연결).」)* 새 VFX 시각 수용 OPEN — 트레이서 단독의 시각 수용은 별도 확인 기록 없음. [이전 연결 단계](../History/ImplementationVerificationHistory.md#role-maintenance-20261016-assets-vfx-04) |
| Transcendence | MushroomBomber | `vfx_mushroombomber_impact.prefab` | 연결 구현(2026-10-13 실측: `EffectPreset_MushroomBomber_Impact` → `UnitEffectConfig` impactPreset)·양 peer ImpactPlay 관측 · **사용자 시각 승인(2026-10-13 1차 실기, [Research](../_Tasks/2026-10-13/13_53_vfx-code-followups/Research.md) 8-2 T-3)**. 짧은 포자 burst/fade·nonloop·StopAction None. 과거 독구름 표현은 superseded; 3초 지면 damage zone은 없고 recipient DoT3초 유지. 정밀 visual·전체 lifecycle 수용 OPEN. [이전 연결 단계](../History/ImplementationVerificationHistory.md#role-maintenance-20261016-assets-vfx-04) |

#### 유닛 사망 이펙트

> **2026-10-14 실측:** 아래 유닛별 파일은 아직 없다. 현재 25종 모두 공용 `EffectPreset_Unit_Death_Common` → `vfx_unit_death.prefab`(`UnitEffectConfig` deathPreset)을 쓴다. **유닛 사망은 공용 하나로 사용하고 개별 VFX는 제작하지 않는다(2026-12-13 사용자 결정).** 아래 유닛별 행은 제작 예정 목록이 아니다.
> *(2026-10-19: CannonCart 사망 VFX 행과 「Ⅱ. SFX」의 CannonCart 공격·사망 SFX 행에 잘못 복사된 공격 VFX 행 정정 문구를 제거하고 원래 비고로 되돌림 — 그 정정은 「유닛 공격 이펙트」 CannonCart 행에만 해당)*

| 종족 | 유닛명 | 파일명 | 비고 |
|------|--------|--------|------|
| Human | Pistoleer | `vfx_pistoleer_death.prefab` | |
| Human | Assault | `vfx_assault_death.prefab` | |
| Human | Sniper | `vfx_sniper_death.prefab` | |
| Human | LittleKnight | `vfx_littleknight_death.prefab` | |
| Human | SpearMan | `vfx_spearman_death.prefab` | |
| Human | BattleAxe | `vfx_battleaxe_death.prefab` | |
| Human | Tank | `vfx_tank_death.prefab` | |
| Human | CannonCart | `vfx_cannoncart_death.prefab` | |
| Spirit | EmberSpirit | `vfx_emberspirit_death.prefab` | |
| Spirit | FlameSpirit | `vfx_flamespirit_death.prefab` | |
| Spirit | InfernoSpirit | `vfx_infernospirit_death.prefab` | |
| Spirit | DustSpirit | `vfx_dustspirit_death.prefab` | |
| Spirit | BoulderSpirit | `vfx_boulderspirit_death.prefab` | |
| Spirit | QuakeSpirit | `vfx_quakespirit_death.prefab` | |
| Spirit | TideSpirit | `vfx_tidespirit_death.prefab` | |
| Spirit | StreamSpirit | `vfx_streamspirit_death.prefab` | |
| Spirit | TorrentSpirit | `vfx_torrentspirit_death.prefab` | |
| Transcendence | FoxMagician | `vfx_foxmagician_death.prefab` | |
| Transcendence | BearGuard | `vfx_bearguard_death.prefab` | |
| Transcendence | LionKnight | `vfx_lionknight_death.prefab` | |
| Transcendence | RhinoBreaker | `vfx_rhinobreaker_death.prefab` | |
| Transcendence | EagleArcher | `vfx_eaglearcher_death.prefab` | |
| Transcendence | RabbitTrickster | `vfx_rabbittrickster_death.prefab` | |
| Transcendence | MushroomBomber | `vfx_mushroombomber_death.prefab` | |
| Transcendence | BloomFairy | `vfx_bloomfairy_death.prefab` | |

#### 유닛 특수 효과 이펙트

> BloomFairy 치료는 아군 1명에게 거는 **지속 회복(HoT)**이다 — 규칙: [GameSystemRules_Units.md](../GameSystemRules/GameSystemRules_Units.md) **규칙 34**.
> 공격 순간 1회 재생되는 「유닛 공격 이펙트」와 달리 **치료받는 아군에 붙어 회복이 이어지는 동안 루프 재생**되므로 이 절에 따로 둔다.
> 꽃요정의 `attackPreset` 칸에 연결하지 않는다 — 그 칸은 치료하는 꽃요정 자신의 위치에서 1회 재생한다.
> MushroomBomber 독 상태 이펙트는 착탄 반경 안에서 **지속 피해**(DoT)를 받는 **적 유닛 각각에 붙어** 피해가 이어지는 동안 루프 재생된다 — 규칙: `GameSystemRules_Units.md` 규칙 34 · 규칙 40. 착탄 지점의 폭발·독구름(1회 재생)은 「유닛 공격 이펙트」 표에 있다.
> ⚠️ 버섯폭격기의 `attackPreset`·`hitPreset` 칸에 연결하지 않는다 — `hitPreset` 은 **맞은 유닛의 종류**로 고르는 칸이라 버섯폭격기가 **맞았을 때** 재생된다.
> InfernoSpirit 화상 상태 이펙트도 같은 부류다 — 단일 대상 on-hit DoT를 받는 적 유닛에 붙어 피해가 이어지는 동안 루프 재생된다(규칙: `GameSystemRules_Units.md` 규칙 34 · 규칙 41). 화상·독은 `UnitEffectConfig`의 `timedDamagePreset`, 힐은 `healPreset` 칸에 연결돼 있다(2026-10-13 실측).
> **2026-10-13 대상 크기 맞춤:** 세 이펙트는 붙는 유닛의 크기 표(`UnitEffectConfig` 「상태 이펙트 크기 맞춤」, 에디터 메뉴 `Hexiege/Effects/Measure Unit Recipient Fit`으로 채움 — 도구 사용법·재실행 시점·정상 값은 [VFXSFXGuide 「상태 이펙트 크기 측정 도구」](VFXSFXGuide.md#상태-이펙트-크기-측정-도구-2026-10-19-추가))에서 정한 균등 배율로 크기가 바뀐다. 측정 도구 스케일 버그(사람형 유닛에서 약 5배)는 재작업 R3(커밋 `84b6ff2a`)에서 고쳤고, 사용자가 재측정한 표로 세 이펙트의 크기·높이가 프리셋 `Local Position Offset` · `Scale Multiplier`로 의도대로 조정됨을 확인했다(2026-10-15 3차 실기, [Research](../_Tasks/2026-10-13/13_53_vfx-code-followups/Research.md) 10절). 재측정 표와 현재 프리셋 값은 커밋 `91371e55`(사용자)에 있다 — Pistoleer 키 0.342 · 최대 키 약 0.53 · 최대 반경 약 0.41 · `manualScale` 없음, Heal·Poison Scale Multiplier 2 · Burn 1 · 오프셋 0(같은 Research 10-3). 값 미세 조정은 사용자가 계속한다. *(2026-10-15 정정: 첫 판의 「`84b6ff2a` 표는 아직 옛 값 — 재측정분은 커밋 전으로 보인다」는 `91371e55`로 해소)* *(2026-10-15 갱신: 종전 「R3 수정·재측정 전에는 크기 시각 수용을 판정하지 않는다」는 해소)*

| 종족 | 유닛명 | 파일명 | 비고 |
|------|--------|--------|------|
| Spirit | InfernoSpirit | `vfx_infernospirit_burn_v3.prefab` | **2026-12-28: v3(그을린 몸 + 몸 위 불꽃 · 연기 · 불티 + 끊어지는 잔불 테두리)로 교체 — 폰 2대 확인(아래 「2026-12-28 새 모습」). v2 프리팹은 되돌리기용으로 남김. 이하 v2까지의 기록:** 연결 구현됨(`EffectPreset_InfernoSpirit_Burn` → `UnitEffectConfig` timedDamagePreset). attack(차지) VFX와 별도 recipient burn loop; DoT 부여·refresh·종료 표현. **2026-10-27 현행: 사용자가 Unity AI로 다시 만든 v2(PS 5개 — 몸 둘레 불꽃 혀·불씨·발밑 빛·연기, 커밋 `7d1b9855`)를 `5dd22db7`로 연결, 프리셋의 폭 맞춤·카메라 쪽 당김은 꺼짐(`_widthFitEnabled` 0 · `_viewPullRadiusRatio` 0, `Scale Multiplier` 1). 뒤집힌 Client에서 회전 중 옆으로 튀던 문제는 따라가기 직전 바로잡기로 수정(`ec621589`). 04:15 멀티 실기 사용자 「특별히 문제 발견되지 않음」 → 사용자 테스트 PASS(2026-10-27, 회귀 스위트는 무언급 PASS 간주).** 「눈에 띄는 느낌은 아님, 지금 상태로도 사용 가능」 → 가시성 강화는 [ROADMAP](../ROADMAP.md) 후속. 옛 `vfx_infernospirit_burn.prefab`(PS 2개, 큰 불꽃 그림 1장)은 롤백용으로 남아 있고 에셋·코드 참조 0(삭제는 사용자 승인 뒤 후보). 근거: [Task](../_Tasks/2026-10-26/18_34_status-effect-width-fit/Research.md). *(2026-10-27 갱신: 종전 파일명 `vfx_infernospirit_burn.prefab`, 「PS 2개(루트·`Flame_Haze`). 프리팹 모양 사용자 승인 · R3 재측정 뒤 프리셋으로 위치·크기 조정됨 확인(2026-10-15 3차 실기) / 값 미세 조정 사용자 진행 중 · 전체 실기 수용 별도」)* *(2026-10-15 갱신, 2026-10-19 병합 반영: 종전 「fitting/크기 조정 보류」 및 「위치·크기 조정 필요(1차 실기 「더 아래·조금 더 작게」) / R3 재측정 뒤 재확인」)* [근거](../History/ImplementationVerificationHistory.md#role-maintenance-20261016-assets-vfx-05) |
| Transcendence | MushroomBomber | `vfx_mushroombomber_poison_v3.prefab` | **2026-12-28: v3(머리 · 어깨에서 흘러내리는 독 + 떨어지는 방울 + 바닥 자국 + 몸 옆의 옅은 김 + 보라 테두리 빛)로 교체, 카메라 쪽 당김 1.75 — 폰 2대 확인(아래 「2026-12-28 새 모습」). 같은 날 먼저 넣었던 v2(몸 둘레에서 올라오는 입체 방울)와 옛 프리팹은 되돌리기용으로 남김. 이하 옛 프리팹까지의 기록:** 연결 구현됨(2026-10-13 실측: `EffectPreset_MushroomBomber_Poison` → `UnitEffectConfig` timedDamagePreset). **프리팹 사용자 재제작(커밋 `10a38cc0`, PS 4개) · 프리팹 사용자 승인(2026-10-15) · R3 재측정 뒤 프리셋으로 크기·높이 조정됨 확인(3차 실기) / 값 미세 조정 사용자 진행 중** *(2026-10-15 갱신: 종전 「모양 OK(2차 실기) / 유닛 위 크기·높이 과대 — R3 재측정 뒤 재확인」 — 과대는 측정 도구 버그 탓이었다)*. *(2026-10-27 추가: 화상과 같은 presenter라 뒤집힌 Client 회전 중 튐 수정 `ec621589`이 함께 적용됐다 — 04:15 멀티 실기 양쪽 각 5건, 사용자 육안 문제 없음. 프리셋·프리팹은 바뀌지 않았다. 「눈에 띄는 느낌은 아님」 → 가시성 강화 후속(ROADMAP), [Task](../_Tasks/2026-10-26/18_34_status-effect-width-fit/Research.md))* "이 유닛이 중독됐다"를 보여 주는, DoT 대상 적 유닛 중심에 모여 따라가는 loop(1차 실기의 「주변 칸으로 퍼짐」은 재제작으로 대체). DoT 만료·대상 사망 시 방출 정지(남은 입자는 자연 소멸), 재부여 시 끊지 않고 유지 — same-owner refresh noRestart·overwrite 종료교체·drain/lease 계약 유지; 조기 Stop·forced Teardown 시간 경계와 정밀 visual 수용 OPEN. 건물에는 붙지 않는다(건물 DoT 신설 없음). [근거](../History/ImplementationVerificationHistory.md#role-maintenance-20261016-assets-vfx-05) |
| Transcendence | BloomFairy | `vfx_bloomfairy_heal_v2.prefab` | **2026-12-28: v2(입체 잎 · 꽃 + 초록 테두리 빛)로 교체 — 폰 2대 확인(아래 「2026-12-28 새 모습」). 옛 프리팹은 되돌리기용으로 남김. 이하 옛 프리팹까지의 기록:** healPreset→recipient VFX 연결됨. 전 PS loop·동일 HoT refresh noRestart·종료 StopEmitting/drain/lease. native self-validation과 양 peer 관측은 확보했지만 강제 cleanup은 자연 종료 PASS가 아니다. Client NotStarted는 수신 후 LocalDeath 취소로 확인(미수신·MissingAsset 아님). **3차 실기(2026-10-15)에서 PS 4개 프리팹 힐 재생 사용자 PASS, R3 재측정 뒤 크기·높이가 프리셋으로 조정됨 확인 — 값 미세 조정은 사용자 진행 중.** 전체·visual 수용 OPEN 중 이 두 가지만 닫혔고 Client C3 failures64 등 나머지 축은 그대로다([Research](../_Tasks/2026-10-13/13_53_vfx-code-followups/Research.md) 10절). *(2026-10-13 갱신: 프리팹은 사용자 결정으로 `Bloom_Ring`을 빼 **PS 4개**이며, 코드의 「정확히 5개」 검사는 「1개 이상 + 시스템별 계약」으로 완화됐다(커밋 `d3f9abb1`). 종전 「all5PS」 표기는 옛 프리팹 기준. 1차 실기 「크기는 괜찮지만 너무 높이 올라간다」 → R2-3 조정 → R3 재측정 뒤 위 확인)* [관측 근거](../History/ImplementationVerificationHistory.md#role-maintenance-20261016-assets-vfx-02) |

> **2026-12-28 새 모습(사용자 선택 — 화상 = 그을린 몸, 독 = 흘러내리는 독 + 옅은 김, 힐 = 입체 조각 + 테두리 빛). 자동 검증과 폰 2대 시험 통과(2026-12-28). 많은 유닛이 엉켰을 때의 프레임 비교는 일부만 했다:**
> - 만드는 스크립트: `Tools/AssetGen/status_effects/build_status_effects.py`(텍스처 9 · 모델 2 · 재질 16 · 프리팹 4 · 프리셋 3개 값). 값은 스크립트 안에 있고, 에디터에서 고친 값은 다시 돌리면 지워진다.
> - **되돌리기:** `python Tools/AssetGen/status_effects/build_status_effects.py --restore` — 프리셋 3개가 옛 프리팹(`vfx_mushroombomber_poison` · `vfx_bloomfairy_heal` · `vfx_infernospirit_burn_v2`)과 옛 배율을 다시 가리킨다. 자동 검증의 기대값(프리팹 경로 · 당김 · 몸 재질)은 새 모습 기준이라 그때 함께 되돌린다. 독만 먼저 넣었던 v2로 바꾸려면 `--poison-v2`를 붙인다.
> - **테두리만 끄기:** `UnitEffectConfig` 「Status Outline Enabled」를 끈다. 몸 위 빛 · 그을음 · 파티클은 남는다.
> - 작업 문서: [Research](../_Tasks/2026-12-28/12_16_status-effects-polish/Research.md) · [Plan](../_Tasks/2026-12-28/12_16_status-effects-polish/Plan.md)(Unity 확인 목록 포함).
> - 몸 빛 · 그을음 · 흘러내리는 독 · 테두리 · 둘레 맞춤의 원리와 조건은 [VFXSFXGuide](VFXSFXGuide.md) 「유닛에 붙는 상태 이펙트의 모양」에 있다.

#### Bloom HoT 최신 관측 근거

recipient HoT의 writer→current-state replication→presenter 연결과 양 peer playback/종료 관측을 확보했다. 동일 owner refresh는 재시작하지 않으며 종료 시 StopEmitting·tail drain·lease 반환을 구분한다. revision 전환·수신 후 LocalDeath 취소는 미수신/에셋 누락으로 세지 않는다. forced Teardown은 natural drain PASS가 아니고 local ROOT PASS는 formal CrossAudit가 아니다. Client C3 실패·clock 인과와 전체 visual·HP/text 수용은 별도 OPEN이다. 이후 관측과 잔여는 [전투 감사표](UnitCombatAssetMatrix.md)를 따른다. 상세 수치·raw 경로·행 근거는 [관측 원문](../History/ImplementationVerificationHistory.md#role-maintenance-20261016-assets-vfx-02)에 보존한다.

<a id="신규-프리팹-연결-실측-2026-10-09"></a>
<a id="bloom-자동-검증빌드초기-fail-이력"></a>

당시 GUID 참조0·초기 fixture 실패·native 검증·빌드 관측은 [관측 원문](../History/ImplementationVerificationHistory.md#role-maintenance-20261016-assets-vfx-02)에 보존한다. 현재 미연결 상태나 새 빌드 성공 판정으로 사용하지 않는다.

#### 신규 프리팹 연결 실측 (2026-10-13 현행)

> **[2026-10-13 갱신 — 2026-10-09 실측(5개 GUID 참조 0건) 원문은 위 관측 원문에 보존]** 같은 방법(`.meta` GUID를 `Assets` 안 `.asset/.unity/.prefab/.cs`에서 검색)으로 다시 재면 다섯 GUID가 모두 각 preset에서 참조되고, 그 preset들은 다시 설정 자산에서 참조된다 — 즉 **현재는 모두 게임 연결 상태**다. native 재생·시각 수용 판정은 각 행 비고를 따른다.
>
> | 프리팹 | 참조하는 preset | preset을 참조하는 설정 칸 |
> |---|---|---|
> | Mushroom tracer | `EffectPreset_MushroomBomber_Tracer` | `UnitEffectConfig` MushroomBomber tracerPreset |
> | Mushroom impact | `EffectPreset_MushroomBomber_Impact` | `UnitEffectConfig` MushroomBomber impactPreset |
> | Mushroom poison | `EffectPreset_MushroomBomber_Poison` | `UnitEffectConfig` MushroomBomber timedDamagePreset |
> | Inferno burn | `EffectPreset_InfernoSpirit_Burn` | `UnitEffectConfig` InfernoSpirit timedDamagePreset |
> | RuneSpire attack | `EffectPreset_RuneSpire_Attack` | `BuildingEffectConfig` 타워 공격 프로필(`_towerAttackProfiles`)의 Spirit(race 1) 행 `launchPreset` *(2026-11-03 갱신 — 타워 공격 표현 개편으로 칸 이동, 같은 GUID. 종전 「`BuildingEffectConfig` AutoTower 공격 목록의 Spirit(race 1) 행」)* |

#### 건물 공격 이펙트

| 종족 | 건물명 | 파일명 | 비고 |
|------|--------|--------|------|
| Human | CannonTower (AutoTower + Human) | actual Assault production `vfx_pistoleer_attack` 재사용 | 별도 preset의 prefab 참조만 교체. Tank/Cannon=actual Tank, SFX/offset 불변. *(2026-10-21 갱신: 서버 권위 투사체 단계 C `b819dc51`부터 이 발사 VFX를 포구(`ProjectileConfig` `_humanTowerMuzzleOffset` (0, 0.405, 0.17), Red는 반전 — preset `_localPositionOffset`은 (0,0,0) 그대로)에서 내고, 포탄 tracer·착탄은 `BuildingEffectConfig` `_autoTowerProjectiles` Human(race 0) 행 → `EffectPreset_Cannon_Tracer`·`EffectPreset_Cannon_Impact`(CannonCart와 같은 프리팹). *(2026-11-03 추가: 발사·tracer·착탄 preset은 타워 공격 프로필 Human 행(투사체 · 포구 기준)으로 옮겨졌고 값은 같다 — 옛 칸 삭제, 빌드 멀티 실기에서 양쪽 화면 개편 전과 같음 사용자 확인. [타워 개편 Plan 15절](../_Tasks/2026-11-02/15_48_tower-attack-presentation-restructure/Plan.md#15-implementation-and-user-test))* 사용자 「테스트 완료 · 육안상 특별한 문제 없음」, 포구 좌표 직접 로그 없음 — [Research 15절](../_Tasks/2026-10-19/13_30_server-authoritative-projectile/Research.md#15-stage-c-human-cannon-tower-check-20261021). 종전 끝 문장 「정적 검증과 이전 세대 native를 구분하며 새 native·실기 visual 미확인.」은 2026-10-10 연결 단계 기준)* [근거](../History/ImplementationVerificationHistory.md#role-maintenance-20261016-assets-vfx-06) |
| Spirit | RuneSpire | `vfx_runespire_attack.prefab` | 연결 구현됨(2026-10-13 실측: `EffectPreset_RuneSpire_Attack` → `BuildingEffectConfig` AutoTower Spirit 행. *2026-11-03: 타워 공격 프로필 Spirit 행(번개 · 타워 위치 기준)으로 옮김 — 같은 preset, 빌드 멀티 실기 개편 전과 같음 사용자 확인*). **크리스털 시작점 사용자 확인 PASS(2026-10-13 2차 실기) · 살아 있는 대상 가슴 높이 조준 PASS(2026-10-15 3차 실기) · 맞는 순간 대상이 죽을 때의 끝점(표 가슴 높이) PASS(2026-11-10 — [Task Plan 12절](../_Tasks/2026-11-09/19_52_runespire-bolt-death-endpoint/Plan.md#12-implementation-and-user-test))** *(2026-11-10 갱신 — 종전 「/ ⚠️ OPEN: 맞는 순간 대상이 죽으면 끝점이 살짝 어긋남(원인 미검증 — Research 10-4)」)* *(2026-10-15 갱신: 종전 「가슴 높이 조준은 R3 재측정 뒤 판정」. 2026-10-19 병합 반영: 종전 「원래 피격 대상 endpoint 추적 … 별도 후속/보류」는 2026-10-13 구현으로 해소)* — 타워 공격 번개. 2026-10-13부터 번개가 보이는 동안 **원래 맞은 유닛만** 화면 표현으로 따라가고(사망·제거·교체 시 마지막 지점에 고정, 다른 유닛으로 옮겨 가지 않음), 시작점 = 타워 + preset 위치 보정(현재 Y 0.65 = 크리스털 높이), 끝점 = 맞은 유닛 발밑 + 가슴 높이(크기 표의 키 × 0.6, 표에 없으면 0.6m), 조준·길이는 3D. 규칙: `GameSystemRules_Buildings.md` 방어 타워 시스템 규칙 12의 2026-10-13 블록. 기존 즉발 서버 피해·타겟 선택 불변. 정밀 시각 수용은 별도이며 *(2026-11-10 — 종전 「위 OPEN 포함」, 그 OPEN은 해결)* SFX 미제작(전용 번개 소리 — 효과음 task 2단계 대상, 아래 「유닛 공격 사운드」 끝). *(2026-11-03: 타워 공격음 재생 자리와 `SoundConfig` 칸은 만들어졌고 칸이 비어 있어 무음)* [근거](../History/ImplementationVerificationHistory.md#role-maintenance-20261016-assets-vfx-06) |
| Transcendence | VineTower (AutoTower + Transcendence) | 미지정 → **계획: `vfx_vinetower_attack.prefab` (제안 파일명, 미착수 — 아래 블록). 덩굴 모델 제작은 Unity AI 크레딧 소진으로 보류(사용자 2026-11-03 — [VineTower Plan](../_Tasks/2026-11-02/14_40_vinetower-attack-design/Plan.md) 상태 줄)** *(2026-12-28: 덩굴 모델 3종은 코드로 **제작됨 · 미연결** — `Art/VFX/VineTower/`. 사용자가 기본 공격에는 혼잡할 것이라고 해 보관만 하고, 기본 공격은 작은 가시로 다시 시안을 냈다 — [Plan 16절](../_Tasks/2026-11-02/14_40_vinetower-attack-design/Plan.md#16-code-made-vines))* **→ 2026-12-28 연결: `vfx_vinetower_attack.prefab`(잔가시 6개, 큰 유닛에서 최대 1.75배) · `EffectPreset_VineTower_Attack` — 폰 2대 확인. 공격 때 하얗게 번쩍이던 문제는 고쳐 2026-12-29 폰에서 나오지 않음. SFX = 미제작([Plan 17절](../_Tasks/2026-11-02/14_40_vinetower-attack-design/Plan.md#17-small-thorns))** | 타 종족 fallback 금지. VFX 미지정이 기존 서버 피해를 차단·변경하지 않음. *(2026-10-15 실측: `BuildingEffectConfig.asset` `_autoTowerAttacks`에는 race 0(Human)·1(Spirit) 두 행뿐이고, `EffectManager.cs` 529행이 Transcendence 타워를 `UnspecifiedTranscendence`로 재생하지 않는다. `Prefabs/VFX/Buildings/`에 vinetower 공격 프리팹 없음 — 현재 공격 VFX 연결 0건)* *(2026-11-03 정정: 「529행」은 2026-10-15 당시 표기이고 타워 개편 직전 그 분기는 558행이었다. 개편(2026-11-03)으로 그 분기와 `_autoTowerAttacks` 칸은 없어졌다 — 지금은 `BuildingEffectConfig` 타워 공격 프로필에 Transcendence 행이 없어 `EffectManager.PlayAttackEffect`가 `TowerProfileEmpty`로 재생하지 않는다(실패로 세지 않음). 빌드 멀티 실기에서 VineTower는 연출 없이 피해만 — 사용자 확인. 연결 0건은 그대로)* *(2026-12-28: 프로필에 Transcendence 행을 넣어 이제 재생한다 — 위 「연결 0건」 · 「행이 없어」는 그전 상태)* |

> **VineTower 공격 VFX 계획 (2026-10-15 사용자 아이디어 기록 — 계획만, 미착수·미승인 구현):**
> - **채택 컨셉 (A) 가시 덩굴 솟구치기:** 대상 유닛 발밑 땅에서 가시 덩굴이 솟구쳐 대상을 휘감듯 내리치고 다시 땅속으로 들어간다. 흙·파편 파티클이 함께 튄다. [CommonAssetGuide](CommonAssetGuide.md)의 VineTower 「방어 타워 — 덩굴 지하 공격」 컨셉과 맞는다.
> - **구성:** 덩굴은 **애니메이션되는 메시 오브젝트**(솟구침 → 휘감기 → 들어감) + 흙·파편 **파티클**. 착탄형 이펙트이므로 대상 위치 지면에 놓는다(같은 가이드의 착탄 배치 원칙 — [VFXSFXGuide](VFXSFXGuide.md) 「Unity AI 프롬프트 작성 규칙 — 코드 계약」).
> - ⚠️ **코드 선행 조건:** 현재 풀은 **파티클이 모두 사라지면** 아이템을 반환한다(`VfxPoolItem.cs` 548행 `AnyAlive()` 기준, 494행 반환 판정). 애니메이션 메시가 파티클보다 오래 보여야 하면 그 전에 반환돼 잘리므로, **애니메이션 길이를 반환 시점에 반영하는 방법**(예: 애니메이션 종료 신호 또는 고정 수명)이 코드에 필요하다 — 설계·승인 대상. 같은 494행의 파도 경로(`_waveDriven`이면 `_wave.Duration`이 지날 때까지 반환하지 않음)가 「정해진 수명만큼 유지」의 기존 선례다. 또 Transcendence 타워 행을 `BuildingEffectConfig`에 추가하면 `EffectManager.cs` 529행의 「Transcendence 미지정」 분기와 「방어 타워 시스템」 규칙 12의 Transcendence 미지정 서술도 함께 바뀐다(규칙 변경은 사용자 승인 후). *(2026-11-03: 타워 개편으로 그 분기는 없어졌고 규칙 12는 「VineTower 프로필이 비어 있으면 재생하지 않음」으로 개정됐다 — 이제 VineTower 행(지면 분출 · 대상 발밑 기준)을 채우면 코드 변경 없이 재생된다. 풀 반환 수명 문장(548 · 494행)은 VineTower task가 정리한다 — [VineTower Plan](../_Tasks/2026-11-02/14_40_vinetower-attack-design/Plan.md) 9절 G-7)*
> - **기각안 (B) 가시 씨앗 투사체:** 타워에서 가시 씨앗을 쏘아 날리는 방식 — 덩굴 지하 공격 컨셉과 맞지 않아 채택하지 않았다.
> - SFX(`sfx_vinetower_attack` 계열)는 아직 정하지 않았다(`GameSystemRules_Sound.md` 규칙 15 — VFX 연결 시 SFX 쌍 또는 「미제작」 주석). *(2026-11-02: 효과음 task 2단계 대상 — 덩굴 이펙트 확정 뒤 정한다)*

#### 건물 파괴 이펙트

> **별도 VFX 없음(2026-12-13 사용자 결정).** 아래 행은 제작 예정 목록이 아니다.

| 종족 | 건물명 | 파일명 | 비고 |
|------|--------|--------|------|
| Human | Castle | `vfx_castle_destroy.prefab` | 본기지 |
| Human | MiningPost | `vfx_miningpost_destroy.prefab` | |
| Human | CannonTower | `vfx_cannontower_destroy.prefab` | |
| Human | FlightFacility | `vfx_flightfacility_destroy.prefab` | |
| Human | TechnicalLaboratory | `vfx_technicallaboratory_destroy.prefab` | |
| Human | TrainingCamp | `vfx_trainingcamp_destroy.prefab` | |
| Human | WarAcademy | `vfx_waracademy_destroy.prefab` | |
| Human | Barracks | `vfx_barracks_destroy.prefab` | |
| Human | Gunsmith | `vfx_gunsmith_destroy.prefab` | |
| Human | Armory | `vfx_armory_destroy.prefab` | |
| Human | WeaponForge | `vfx_weaponforge_destroy.prefab` | |
| Human | Garage | `vfx_garage_destroy.prefab` | |
| Human | VehicleBay | `vfx_vehiclebay_destroy.prefab` | |
| Spirit | SpiritNexus | `vfx_spiritnexus_destroy.prefab` | 본기지 |
| Spirit | ManaRift | `vfx_manarift_destroy.prefab` | |
| Spirit | RuneSpire | `vfx_runespire_destroy.prefab` | |
| Spirit | MagicSpirit | `vfx_magicspirit_destroy.prefab` | |
| Spirit | AstronomicalSpirit | `vfx_astronomicalspirit_destroy.prefab` | |
| Spirit | FireSpire | `vfx_firespire_destroy.prefab` | |
| Spirit | BlazeConduit | `vfx_blazeconduit_destroy.prefab` | |
| Spirit | InfernoCore | `vfx_infernocore_destroy.prefab` | |
| Spirit | AquaSpring | `vfx_aquaspring_destroy.prefab` | |
| Spirit | TidalNexus | `vfx_tidalnexus_destroy.prefab` | |
| Spirit | OceanicHeart | `vfx_oceanicheart_destroy.prefab` | |
| Spirit | StoneMound | `vfx_stonemound_destroy.prefab` | |
| Spirit | TerraForge | `vfx_terraforge_destroy.prefab` | |
| Spirit | GaeaSanctum | `vfx_gaeasanctum_destroy.prefab` | |
| Transcendence | ElderTree | `vfx_eldertree_destroy.prefab` | 본기지 |
| Transcendence | FungalNode | `vfx_fungalnode_destroy.prefab` | |
| Transcendence | VineTower | `vfx_vinetower_destroy.prefab` | |
| Transcendence | MistShrine | `vfx_mistshrine_destroy.prefab` | |
| Transcendence | WillowShrine | `vfx_willowshrine_destroy.prefab` | |
| Transcendence | AncientGrove | `vfx_ancientgrove_destroy.prefab` | |
| Transcendence | PrimalAltar | `vfx_primalaltar_destroy.prefab` | |
| Transcendence | PrimalDen | `vfx_primalden_destroy.prefab` | |
| Transcendence | PrimalSanctuary | `vfx_primalsanctuary_destroy.prefab` | |
| Transcendence | FeralAltar | `vfx_feralaltar_destroy.prefab` | |
| Transcendence | FeralDen | `vfx_feralden_destroy.prefab` | |
| Transcendence | FeralSanctuary | `vfx_feralsanctuary_destroy.prefab` | |
| Transcendence | SporePatch | `vfx_sporepatch_destroy.prefab` | |
| Transcendence | FloralNursery | `vfx_floralnursery_destroy.prefab` | |

#### 건물 업그레이드 이펙트

> **별도 VFX 없음(2026-12-13 사용자 결정).** 아래 행은 제작 예정 목록이 아니다.

> 업그레이드 가능한 건물에만 적용. 해당하지 않는 항목은 삭제.

| 종족 | 건물명 | 파일명 | 비고 |
|------|--------|--------|------|
| Human | Castle | `vfx_castle_upgrade.prefab` | |
| Human | MiningPost | `vfx_miningpost_upgrade.prefab` | |
| Human | CannonTower | `vfx_cannontower_upgrade.prefab` | |
| Human | FlightFacility | `vfx_flightfacility_upgrade.prefab` | |
| Human | TechnicalLaboratory | `vfx_technicallaboratory_upgrade.prefab` | |
| Human | TrainingCamp | `vfx_trainingcamp_upgrade.prefab` | |
| Human | WarAcademy | `vfx_waracademy_upgrade.prefab` | |
| Human | Barracks | `vfx_barracks_upgrade.prefab` | |
| Human | Gunsmith | `vfx_gunsmith_upgrade.prefab` | |
| Human | Armory | `vfx_armory_upgrade.prefab` | |
| Human | WeaponForge | `vfx_weaponforge_upgrade.prefab` | |
| Human | Garage | `vfx_garage_upgrade.prefab` | |
| Human | VehicleBay | `vfx_vehiclebay_upgrade.prefab` | |
| Spirit | SpiritNexus | `vfx_spiritnexus_upgrade.prefab` | |
| Spirit | ManaRift | `vfx_manarift_upgrade.prefab` | |
| Spirit | RuneSpire | `vfx_runespire_upgrade.prefab` | |
| Spirit | MagicSpirit | `vfx_magicspirit_upgrade.prefab` | |
| Spirit | AstronomicalSpirit | `vfx_astronomicalspirit_upgrade.prefab` | |
| Spirit | FireSpire | `vfx_firespire_upgrade.prefab` | |
| Spirit | BlazeConduit | `vfx_blazeconduit_upgrade.prefab` | |
| Spirit | InfernoCore | `vfx_infernocore_upgrade.prefab` | |
| Spirit | AquaSpring | `vfx_aquaspring_upgrade.prefab` | |
| Spirit | TidalNexus | `vfx_tidalnexus_upgrade.prefab` | |
| Spirit | OceanicHeart | `vfx_oceanicheart_upgrade.prefab` | |
| Spirit | StoneMound | `vfx_stonemound_upgrade.prefab` | |
| Spirit | TerraForge | `vfx_terraforge_upgrade.prefab` | |
| Spirit | GaeaSanctum | `vfx_gaeasanctum_upgrade.prefab` | |
| Transcendence | ElderTree | `vfx_eldertree_upgrade.prefab` | |
| Transcendence | FungalNode | `vfx_fungalnode_upgrade.prefab` | |
| Transcendence | VineTower | `vfx_vinetower_upgrade.prefab` | |
| Transcendence | MistShrine | `vfx_mistshrine_upgrade.prefab` | |
| Transcendence | WillowShrine | `vfx_willowshrine_upgrade.prefab` | |
| Transcendence | AncientGrove | `vfx_ancientgrove_upgrade.prefab` | |
| Transcendence | PrimalAltar | `vfx_primalaltar_upgrade.prefab` | |
| Transcendence | PrimalDen | `vfx_primalden_upgrade.prefab` | |
| Transcendence | PrimalSanctuary | `vfx_primalsanctuary_upgrade.prefab` | |
| Transcendence | FeralAltar | `vfx_feralaltar_upgrade.prefab` | |
| Transcendence | FeralDen | `vfx_feralden_upgrade.prefab` | |
| Transcendence | FeralSanctuary | `vfx_feralsanctuary_upgrade.prefab` | |
| Transcendence | SporePatch | `vfx_sporepatch_upgrade.prefab` | |
| Transcendence | FloralNursery | `vfx_floralnursery_upgrade.prefab` | |

#### 건물 특수 효과 이펙트

> MistShrine 물안개 힐은 **2026-08-12 기준 로직·UI 구현 완료**(에디터 싱글플레이 실기 검증 완료 · 2026-11-25 멀티 검증 PASS — 종전 「멀티 미검증」)이고, 아래 이펙트도 **2026-12-13 제작·연결 완료**됐다.
> cast/loop 프리팹을 `BuildingEffectConfig`에 연결하고 확정·수신 이벤트로 호스트·클라이언트 양쪽에서 재생한다. **사용자 인게임 확인 완료(2026-12-13)** — 경계 링 바깥 = 힐 반경 3, 안개는 범위 안에 머무는 형태로 조정·수용됐다.
> 규칙: [`GameSystemRules/GameSystemRules_Buildings.md`](../GameSystemRules/GameSystemRules_Buildings.md) **MistShrine 물안개 힐 시스템 규칙 26**.
> 물안개는 **뿌리는 순간**(1회)과 **지속 중**(루프)의 두 국면이 있어 이펙트를 분리한다.

| 종족 | 건물명 | 파일명 | 비고 |
|------|--------|--------|------|
| Transcendence | MistShrine | `vfx_mistshrine_mist_cast.prefab` | **제작·연결 완료(2026-12-13)** — 물안개 시전 순간 1회 재생. 얇은 확산 링 + 안개 분출 + 회복 반짝이. 사용자 인게임 확인 완료 |
| Transcendence | MistShrine | `vfx_mistshrine_mist_loop.prefab` | **제작·연결 완료(2026-12-13)** — 물안개 지속 중 루프 재생. 건물 중심 고정(이동하지 않음), 지속시간 종료·시전 건물 파괴 시 즉시 정지. 경계 링 바깥 = 힐 반경 3, 안개는 범위 안에 머무름. 사용자 인게임 확인 완료 |

> **범위 표시 반투명 원형 UI는 이 문서 대상이 아니다.** VFX가 아니라 UI/셰이더 영역이며,
> 기존 지면 데칼 셰이더 `Assets/_Project/Shaders/SkillAimOverlay.shader` 재사용을 우선 검토한다(같은 문서 규칙 27).

#### 스킬 발동 이펙트

> 스킬 자산(`Resources/Config/Skills/*.asset`)의 「발동 VFX 프리팹」 칸에 연결한다(EffectPreset 아님). 재생 계약은 [VFXSFXGuide](VFXSFXGuide.md) 「코드 계약」 10번, 규칙은 [스킬 규칙](../GameSystemRules/GameSystemRules_Skills.md) 규칙 7 · 25. *(2026-11-03 추가 — 첫 연결)*

| 종족 | 스킬 | 파일명 | 비고 |
|------|------|--------|------|
| Human | 포격 지원 | `Prefabs/VFX/Buildings/vfx_flightfacility_bombardment.prefab` | **연결됨** — `Skill_Human_Bombardment` 발동 VFX(기준 반경 2), 포탄 7발 동시 낙하. 싱글 · 멀티 사용자 테스트 PASS(2026-11-03, 사용자 종합 판정 — 뒤집힌 화면 무늬 · 반경 변경 크기는 따로 관측 보고 없음). SFX 없음(사용자 결정 — 효과음을 받으면 추가). *(2026-11-09: 스킬 VFX 지면 높이 0.06(`0d5d43a3`)과 착탄층(`Impact_Flash` · `Fireball` · `Smoke`) 높이 수정(`0cd23ea7`) — 착탄층 수정은 사용자 육안 테스트 대기, [EMP Task Plan 11-6](../_Tasks/2026-11-04/03_54_emp-tower-disable/Plan.md#11-implementation-and-user-test))* [포격 Task Plan 10절](../_Tasks/2026-11-03/05_24_support-skill-foundation-bombardment/Plan.md#10-implementation-and-user-test) |
| Human | 공습 — 직선 경고 + 폭격 1회분(V8) | 경고 `Prefabs/VFX/Skills/vfx_airstrike_warning.prefab` · 폭격 `Prefabs/VFX/Skills/vfx_airstrike_strike.prefab` | **경고·폭격 제작·연결 완료 · 사용자 인게임 확인 완료(2026-12-13)** — 경고는 판정 직사각형(길이 6 · 폭 2)에 맞춘 얇은 테두리 + 옅은 주황 채움(구간 5개 경계선 + 진행 방향 갈매기), 수명 1.35초로 마지막 폭격 뒤 사라짐. 폭격은 기존 포격 `vfx_flightfacility_bombardment` 파생(원본 미수정, 조준 표시 제거)으로 구간 폭에 맞춘 단일 폭발, 0.4초부터 0.2초 간격 5회 시작점→끝점 순서. 경고 표시가 지정 방향을 따르지 않고 항상 6시→12시로 보이던 결함은 경고 레이어 정렬을 바꿔 루트 회전·길이 축소를 따르게 수정하고 동쪽·대각선·길이 축소 캡처로 검증, 사용자 인게임 재확인 완료. — `Skill_Human_AirStrike` 「발동 VFX」(직선 경고 — 가운데 원점 · 앞 +Z로 기준 길이 6 · 폭 2, 길이 방향만 맵 안 유효 길이에 맞춰 늘고 줆) · 「폭격 VFX」(폭격 1회분 — 원본 크기, 5회 각 구간에 재생) 두 칸, 둘 다 반복 없음 · Hierarchy. 시험 때 경고 칸 `vfx_emp_pulse` · 폭격 칸 `vfx_flightfacility_bombardment`를 임시로 넣어 양쪽 화면 재생 · 맵 밖 폭격 건너뜀 · 경기 종료 버림을 멀티 로그로 확인한 뒤 비웠다. 재생 계약 [VFXSFXGuide](VFXSFXGuide.md) 「코드 계약」 15번. *(2026-11-18 추가 — [공습 Task Plan 16절](../_Tasks/2026-11-17/09_12_support-skill-air-strike/Plan.md#16-final-result))* |
| Spirit | 메테오 — 바닥 예고 + 떨어지는 몸체 + 착탄 폭발(V2) | 예고 `Prefabs/VFX/Skills/vfx_meteor_telegraph.prefab` · 몸체 `Prefabs/VFX/Skills/vfx_meteor_body.prefab` · 착탄 `Prefabs/VFX/Skills/vfx_meteor_impact.prefab` | **예고 제작·연결 완료 · 착탄 연결 완료 · 사용자 인게임 확인 완료(2026-12-13)** — 예고 `vfx_meteor_telegraph`는 `vfx_meteor_fall` 파생(운석 레이어 3개 제거, 원본 미수정), 고정 경계 링(바깥 = 판정 반경 2) + 수축 카운트다운 링 + 채움 빛, 수명 1.5초로 착탄 순간 종료. 몸체 착탄 때 절반이 타일에 묻히던 현상은 도착 중심 높이를 바닥 + 0.8(`MeteorBodyImpactCenterHeight`)로 올려 수정(낙하 시간·착탄 타이밍 유지). 몸체 제작됨(커밋 `dd9f577` · `43dbf22`) · 몸체 칸 연결됨(`36f5d60`) — 기획과 규격 차이: 바위 구체(Rock_Core) 없음 · 카메라 쪽 당김 값 없음([코드 생성 에셋 시험 Research 4-2](../_Tasks/2026-11-29/10_47_procedural-asset-trial/Research.md)). 착탄 `vfx_meteor_impact`(기존 제작분, Claude 코드 제작 `ce1cd2f` · 사용자 1차 판정 「괜찮음」)를 착탄 칸에 연결했다. 코드로 만든 `vfx_meteor_warning`(`ce1cd2f`)은 **보관 · 미사용** 그대로(사용자 「우선 삭제하지말구 놔둬보자」). [코드 생성 에셋 시험 Plan 13절](../_Tasks/2026-11-29/10_47_procedural-asset-trial/Plan.md#13-result) *(2026-11-30 갱신 — 파일명 칸 직전 「—」, 상태 직전 「**칸 준비됨 · 미제작**」. 아래 칸 설명 · 2026-11-18 시험 기록은 그대로)* — `Skill_Spirit_Meteor` 「발동 VFX」(바닥 예고 — 1회, 기준 반경 2, 재생 속도 = 예고 기준 시간 1.5 ÷ 착탄 지연) · 「떨어지는 몸체 VFX」(반복 — 하늘 한쪽에서 착탄 지연 동안 비스듬히 이동, 착탄 때 꼬리 정지, 루트 배율 1) · 「착탄 VFX」(1회 — 착탄 시각, 기준 반경 2) 세 칸. 시험 때 예고 칸 `vfx_meteor_fall` · 몸체 칸 `vfx_infernospirit_tracer` · 착탄 칸 `vfx_infernospirit_impact`를 임시로 넣어 Client 화면 예고 → 몸체 → 착탄 4회 · 몸체 착탄 정지를 멀티 로그로 확인한 뒤 비웠다(모양 · 크기는 미검증 — 경로 확인용). 예고는 **피해 영역에 맞춰** 만든다(링 바깥 가장자리 = 판정 반경 — 「코드 계약」 17번, 임시 `vfx_meteor_fall`은 링이 2를 가운데로 둔 띠라 조준 원보다 커 보였다 — *2026-11-30: 이 분석은 바닥 층의 보이는 폭 ÷ √2를 반영하지 않아 재검증 필요, 「코드 계약」 17번*). 재생 계약 「코드 계약」 16번, 기획 [스킬 VFX 기획](SkillVFXDesign.md) V2. *(2026-11-18 추가 — [메테오 Task Plan 14절](../_Tasks/2026-11-18/03_34_support-skill-meteor/Plan.md#14-final-result))* |
| Human | EMP — 사용 표시(V5) | `Prefabs/VFX/Skills/vfx_emp_pulse.prefab` | **연결됨** — `Skill_Human_Emp` 발동 VFX(기준 반경 2). 타일에 가려지던 결함은 스킬 VFX 지면 높이 0.06 · `Core_Flash` · `Static_Sparks` 위치 수정으로 고침(`0d5d43a3`). 싱글 · 멀티 사용자 테스트 PASS(2026-11-09, 메인 세션 로그 · 육안 판정 승인). SFX 없음(EMP Q7). [EMP Task Plan 11절](../_Tasks/2026-11-04/03_54_emp-tower-disable/Plan.md#11-implementation-and-user-test) |
| Human | EMP — 탑 무력화 상태(V6) | `Prefabs/VFX/Skills/vfx_emp_disabled.prefab` | **연결됨** — 스킬 자산이 아니라 `BuildingEffectConfig` `_towerDisabledPresets` 3줄(`EffectPreset_EmpDisabled_Human` · `_Spirit` · `_Transcendence`, 무력화된 **상대 종족 탑**에 재생). 보정 0 · 배율 1(탑 높이 측정 전 — **프리셋 조정은 보류 유지, 2026-12-13 사용자 결정**). 멀티 3종 탑 프리셋 찾음 · 양쪽 화면 같은 탑 · 재적용 재시작 없음 · 파괴 즉시 제거 — 사용자 테스트 PASS(2026-11-09). 재생 계약 [VFXSFXGuide](VFXSFXGuide.md) 「코드 계약」 11번 |

| Human | 전술 지령 — 발동(V16) | `Prefabs/VFX/Skills/vfx_tacticalorder_cast.prefab` | **제작·연결 완료 · 사용자 인게임 확인 완료(2026-12-13)** — 시전 건물 위 검 문양(빨강) + 빛 입자. 링 없음 |
| Spirit | 화염의 축복 — 발동(V23) | `Prefabs/VFX/Skills/vfx_flameblessing_cast.prefab` | **제작·연결 완료 · 사용자 인게임 확인 완료(2026-12-13)** — 시전 건물 위 검 문양(빨강) + 빛 입자. 링 없음 |
| Spirit | 대지의 갑주 — 발동(V24) | `Prefabs/VFX/Skills/vfx_eartharmor_cast.prefab` | **제작·연결 완료 · 사용자 인게임 확인 완료(2026-12-13)** — 시전 건물 위 방패 문양(주황) + 빛 입자. 링 없음 |
| Spirit | 물결의 가호 — 발동(V25) | `Prefabs/VFX/Skills/vfx_tideblessing_cast.prefab` | **제작·연결 완료 · 사용자 인게임 확인 완료(2026-12-13)** — 시전 건물 위 십자 문양(하늘빛 초록) + 빛 입자. 링 없음 |
| Transcendence | 재생의 뿌리 — 발동(V15) | `Prefabs/VFX/Skills/vfx_rootsofregeneration_cast.prefab` | **제작·연결 완료 · 사용자 인게임 확인 완료(2026-12-13)** — 시전 건물 위 십자 문양(초록) + 빛 입자. 링 없음 |
| Transcendence | 숲의 포효 — 발동(V13) | `Prefabs/VFX/Skills/vfx_forestroar_cast.prefab` | **제작·연결 완료 · 사용자 인게임 확인 완료(2026-12-13)** — 시전 건물 위 검 문양(빨강) + 빛 입자. 링 없음 |
| Transcendence | 숲의 순풍 — 발동(V12) | `Prefabs/VFX/Skills/vfx_foresttailwind_cast.prefab` | **제작·연결 완료 · 사용자 인게임 확인 완료(2026-12-13)** — 시전 건물 위 날개 문양(하늘색) + 빛 입자. 링 없음 |
| Spirit | 서리 감옥 — 발동 | `Prefabs/VFX/Skills/vfx_frostprison_cast.prefab` | **제작·연결 완료 · 사용자 인게임 확인 완료(2026-12-13)** — 0.7초 안팎 서리 확산·얼음 결정 솟음 |
- 그 밖의 스킬 VFX(`Prefabs/VFX/Skills/`의 첫 `vfx_meteor_fall` — 2026-11-29부터 예고 파생판의 **복사 원본**, 그리고 보관 중인 `vfx_meteor_warning`)는 **아직 어느 자산 · 프리팹 · 씬에서도 참조되지 않는다**(새 두 개는 칸 연결을 하지 않은 상태로 들어왔다 — 코드 생성 에셋 시험 Plan D-1 · 2026-11-30 갱신, 직전 괄호 「다시 만들기로 한 첫 `vfx_meteor_fall`」)(2026-11-18 메테오 시험 때 예고 칸에 임시로 넣었다가 비웠다 — GUID 검색 0건). *(2026-12-13 갱신 — `vfx_meteor_impact`는 메테오 착탄 칸에 연결됨. 2026-11-09 갱신 — EMP 두 프리팹이 위 두 행으로 연결됨. 직전 「`vfx_emp_pulse` · `vfx_emp_disabled` · … 참조되지 않는다(2026-11-03 GUID 검색 0건)」)* 제작 목록과 순서는 [스킬 VFX 기획](SkillVFXDesign.md)(2026-11-18 상설 문서로 이관 — 원본은 [지원 스킬 기획 Plan](../_Tasks/2026-11-02/14_25_race-support-skills-design/Plan.md) 2-1 · 7절)이며, 이 목록에 행을 미리 둘지는 그 Plan 6절에서 정하지 않았다.
- **맵 전체 강화 7종 발동 VFX — 제작·연결·사용자 인게임 확인 완료(2026-12-13):** 전술 지령(V16) · 화염의 축복(V23) · 대지의 갑주(V24) · 물결의 가호(V25) · 재생의 뿌리(V15) · 숲의 포효(V13) · 숲의 순풍(V12). 최종 형태는 링 없이 시전 건물 위에 기본 5종 3D 문양(검·방패·십자·날개·톱니 중 효과별 문양)이 떠오르고 빛 입자가 퍼지는 연출이다. 상세 기획은 [스킬 VFX 기획](SkillVFXDesign.md).

#### 스킬 강화 상태 이펙트

> 강화 스킬(타입 C)로 상태가 걸린 유닛마다 몸에 붙어 따라다니는 반복 이펙트. 스킬 자산의 「강화 상태 VFX」 칸(프리팹 · 크기 배율 · 위치 보정)에 연결한다(EffectPreset 아님). 재생 계약은 [VFXSFXGuide](VFXSFXGuide.md) 「코드 계약」 12번, 규칙은 [스킬 규칙](../GameSystemRules/GameSystemRules_Skills.md) 규칙 7 · 13 · 25. *(2026-11-11 추가)*

| 종족 | 스킬 | 파일명 | 비고 |
|------|------|--------|------|
| Human | 전술 지령 — 강화 상태(V17, 유닛 · 생산 건물) | 유닛 `Prefabs/VFX/Skills/vfx_tacticalorder_status.prefab` · 건물 `Prefabs/VFX/Skills/vfx_tacticalorder_building_status.prefab` | **제작·연결 완료 · 사용자 인게임 확인 완료(2026-12-13)** — 유닛 머리 위 검 문양(빨강), 아군 생산 건물 위 톱니 문양(노랑). 링 없음. 문양이 겹치면 가로 나란히 배열 |
| Spirit | 화염의 축복 — 강화 상태(V18) | `Prefabs/VFX/Skills/vfx_flameblessing_status.prefab` | **제작·연결 완료 · 사용자 인게임 확인 완료(2026-12-13)** — 머리 위 검 문양(빨강) + 빛 입자. 링 없음 |
| Spirit | 대지의 갑주 — 강화 상태(V19) | `Prefabs/VFX/Skills/vfx_eartharmor_status.prefab` | **제작·연결 완료 · 사용자 인게임 확인 완료(2026-12-13)** — 머리 위 방패 문양(주황) + 빛 입자. 링 없음 |
| Spirit | 물결의 가호 — 재생 상태(V26) | `Prefabs/VFX/Skills/vfx_tideblessing_status.prefab` | **제작·연결 완료 · 사용자 인게임 확인 완료(2026-12-13)** — 머리 위 십자 문양(하늘빛 초록) + 빛 입자. 링 없음. 유닛만 적용 |
| Transcendence | 신목의 각성 — 쉴드(V14, 유닛 · 건물) | 유닛 `Prefabs/VFX/Skills/vfx_sacredtreeawakening_status.prefab` · 건물 `Prefabs/VFX/Skills/vfx_sacredtreeawakening_building_status.prefab` | **제작·연결 완료 · 사용자 인게임 확인 완료(2026-12-13)** — 대상 실루엣에 맞는 반투명 청록 돔 + 링(링은 건물 실드에만 사용). 쉴드가 깨지면 즉시 사라짐 |
| Transcendence | 재생의 뿌리 — 재생 상태(V22, 유닛 · 건물) | 유닛 `Prefabs/VFX/Skills/vfx_rootsofregeneration_status.prefab` · 건물 `Prefabs/VFX/Skills/vfx_rootsofregeneration_building_status.prefab` | **제작·연결 완료 · 사용자 인게임 확인 완료(2026-12-13)** — 머리/건물 위 십자 문양(초록) + 빛 입자. 링 없음 |
| Transcendence | 숲의 포효 — 강화 상태(V20) | `Prefabs/VFX/Skills/vfx_forestroar_status.prefab` | **제작·연결 완료 · 사용자 인게임 확인 완료(2026-12-13)** — 머리 위 검 문양(빨강) + 빛 입자. 링 없음 |
| Transcendence | 숲의 순풍 — 강화 상태(V21) | `Prefabs/VFX/Skills/vfx_foresttailwind_status.prefab` | **제작·연결 완료 · 사용자 인게임 확인 완료(2026-12-13)** — 머리 위 날개 문양(하늘색) + 빛 입자. 링 없음 |

- 강화는 **발동 순간 살아 있는 유닛에게만** 적용되는 설계를 유지한다(2026-12-13 사용자 결정 — 이후 생산된 유닛은 효과·VFX 모두 받지 않음). 문양이 여러 개 겹치면 머리 위에서 가로로 나란히 배열되고, 추가·만료 때 부드럽게 재배열된다. 게임 재시작(맵 재로드) 때 남은 VFX를 전부 정리하고, 효과 만료 뒤에도 입자가 풀에 반환될 때까지 유닛을 따라가며 사라지도록 수정했다. 여우마법사(FoxMagician) 발밑 보정값이 꼬리·지팡이 포함 측정으로 치우쳐 있던 것도 바로잡아 화상·독·힐 위치까지 함께 수정됐다(2026-12-13).
- *(2026-11-11 — 칸 이름이 「유닛 상태 VFX」로 바뀌었다. 지속 상태 구역도 같은 칸을 쓴다 — 아래 「스킬 구역 이펙트」.)*

#### 스킬 구역 이펙트

> 지속 상태 구역 스킬(서리 감옥 · 수액 늪)의 바닥 구역 이펙트와, 구역 안 유닛 몸에 붙는 이펙트. 바닥은 스킬 자산의 「구역 VFX」 칸, 몸은 「유닛 상태 VFX」 칸(프리팹 · 크기 배율 · 위치 보정)에 연결한다(EffectPreset 아님). 재생 계약은 [VFXSFXGuide](VFXSFXGuide.md) 「코드 계약」 13번, 규칙은 [스킬 규칙](../GameSystemRules/GameSystemRules_Skills.md) 규칙 7 · 25 · 28. *(2026-11-11 추가)*

| 종족 | 스킬 | 파일명 | 비고 |
|------|------|--------|------|
| Spirit | 서리 감옥 — 바닥 얼음 구역(V3) | `Prefabs/VFX/Skills/vfx_frostprison_zone.prefab` | **제작·연결 완료 · 사용자 인게임 확인 완료(2026-12-13)** — 얼음 바닥 + 경계 링(판정 반경 2) + 얼음 결정 |
| Spirit | 서리 감옥 — 유닛 얼음 상태(V4) | `Prefabs/VFX/Skills/vfx_frostprison_frozen.prefab` | **제작·연결 완료 · 사용자 인게임 확인 완료(2026-12-13)** — 구역 안 유닛에 얼음 결정 부착 |
| Transcendence | 수액 늪 — 호박색 수액 바닥(V9) | `Prefabs/VFX/Skills/vfx_sapswamp_zone.prefab` | **제작·연결 완료 · 사용자 인게임 확인 완료(2026-12-13)** — 호박색 바닥 + 얇은 경계 링 + 끓는 거품. 유닛 상태 VFX 없음 |
| Human | 연막탄 — 연막 구역(V7) | `Prefabs/VFX/Skills/vfx_smokebomb_zone.prefab` | **제작·연결 완료 · 사용자 인게임 확인 완료(2026-12-13)** — 얇은 경계 링 + 회색 연기. 연기는 링 밖으로 걸쳐 퍼져도 되며, 안쪽 유닛 실루엣이 어렴풋이 보이는 농도. 유닛 상태 VFX 없음 |

- 구역 3종(연막·서리 감옥·수액 늪)과 서리 발동 연출은 제작·연결·사용자 인게임 확인을 마쳤다(2026-12-13).

#### 골드 채집 이펙트

> **VFX를 사용하지 않는다(2026-12-13 사용자 결정).** 아래 행은 제작 예정 목록이 아니다.

| 오브젝트 | 파일명 | 비고 |
|---------|--------|------|
| GoldMine | `vfx_goldmine_harvest.prefab` | 루프 재생 |

#### UI 이펙트

> **VFX를 사용하지 않는다(2026-12-13 사용자 결정).** 아래 행은 제작 예정 목록이 아니다.

| 이펙트 | 파일명 | 비고 |
|--------|--------|------|
| 버튼 클릭 | `vfx_ui_button_click.prefab` | |
| 버튼 확인 | `vfx_ui_button_confirm.prefab` | |
| 골드 획득 | `vfx_ui_gold_gain.prefab` | |
| 타이머 완료 | `vfx_ui_timer_complete.prefab` | |

#### 타일 점령 이펙트

> **VFX를 사용하지 않는다(2026-12-13 사용자 결정).** 아래 행은 제작 예정 목록이 아니다.

| 팀 | 파일명 | 비고 |
|----|--------|------|
| Blue | `vfx_tile_capture_blue.prefab` | |
| Red | `vfx_tile_capture_red.prefab` | |

#### 게임 이벤트 이펙트

> **VFX를 사용하지 않는다(2026-12-13 사용자 결정 — 게임 시작·승리·패배).** 아래 행은 제작 예정 목록이 아니다.

| 이벤트 | 파일명 | 비고 |
|--------|--------|------|
| 게임 시작 | `vfx_game_start.prefab` | |
| 승리 | `vfx_game_victory.prefab` | |
| 패배 | `vfx_game_defeat.prefab` | |

---

## Ⅱ. SFX (사운드 이펙트)

### 1. 완성된 SFX

> 청취 승인까지 끝난 「완성」 SFX는 **아직 없다.** 아래는 파일이 있고 게임에 연결된 것의 사실 상태다(2026-11-02 디스크 · `SoundConfig.asset` 대조). *(2026-11-02 갱신 — 종전 「현재 없음」. 그때도 샘플 6종이 연결돼 재생되던 상태였다)*

| 파일 (`Assets/_Project/Audio/SFX/Units/`) | 상태 | 연결 |
|---|---|---|
| `sfx_littleknight_attack.wav` | 보정됨(모노 0.432초) · 게임 안 재생 사용자 확인(2026-11-03 — 묶음 칸 결정은 아님) | `SoundConfig` LittleKnight 공격음 칸 |
| `sfx_eaglearcher_attack.wav` | 보정됨(모노 0.451초) | `SoundConfig` EagleArcher 공격음 칸 |
| `sfx_bearguard_attack.wav` | 생성됨 · 미보정(스테레오 1.045초) | `SoundConfig` BearGuard 공격음 칸 |
| `sfx_boulderspirit_attack.wav` | 생성됨 · 미보정(스테레오 1.045초) | `SoundConfig` BoulderSpirit 공격음 칸 |
| `sfx_emberspirit_attack.wav` | 생성됨 · 미보정(스테레오 1.045초) | `SoundConfig` EmberSpirit 공격음 칸 |

- 이 다섯 파일을 앞으로 어느 묶음 칸에 쓸지(또는 버릴지)는 같은 음량으로 보정한 뒤 다시 들어서 정한다(아래 「유닛 공격 사운드」).
- **연결 안 된 새 파일 3개(2026-11-29, Claude 코드 제작 — `ce1cd2f`):** `Units/sfx_gun_medium_attack.wav` · `Units/sfx_blade_medium_attack.wav` · `UI/sfx_ui_button_click.wav`. 칸에 연결하지 않아 위 표(연결된 것)에 넣지 않았다 — 상태는 아래 「유닛 공격 사운드」 · 「UI 사운드」 행. *(2026-11-30 추가)*
- **삭제된 옛 SFX (커밋 `323dd454`, 2026-11-02 사용자 결정):** `sfx_pistoleer_attack.wav`(1차본 「듣기 싫음」) · `sfx_tank_attack.wav` · `sfx_unit_death.wav`(사망음은 나중에 새로 제작), 임시 효과음 `Audio/Effects/` 6개(`sfx_assault_fire` · `sfx_bullet_hit` · `sfx_healing_magic` · `sfx_healing_magic_soft` · `sfx_healing_magic_v3_organic` · `sfx_gold_collect`), `Audio/SFX_GunShot.wav` · `Audio/SFX_TankBlast.wav`. 그 결과 `SoundConfig.asset`의 BGM 4칸과 Pistoleer 공격음 칸은 「찾을 수 없음」 참조였고, 2026-11-03 1회성 메뉴로 **비웠다**(None — 지금도 무음, 미커밋) — [효과음 task Plan](../_Tasks/2026-11-02/13_39_unit-attack-sfx-tiering/Plan.md) RM-3 · 17절 *(2026-11-03 갱신 — 종전 「… 무음이다 — 칸 정리는 RM-3에서 진행 중」)*.
- VFX 프리팹 4개(`vfx_pistoleer_attack` · `vfx_streamspirit_attack` · `vfx_tank_attack` · `vfx_unit_death`)에 붙어 옛 소리를 AudioManager를 거치지 않고 직접 내던 AudioSource는 위 삭제로 무음이 됐고, 2026-11-03 1회성 메뉴로 4개 모두 **꺼졌다**(`m_Enabled: 0`, 미커밋). 컴포넌트 삭제는 큰 전투 테스트 통과 뒤다(같은 Plan RM-1 · 17절) *(2026-11-03 갱신 — 종전 「컴포넌트 정리(먼저 끄고 테스트 뒤 삭제)는 같은 Plan RM-1에서 진행 중이다」)*.

---

### 2. 제작 예정 SFX

#### 유닛 공격 사운드

> 유닛 공격음은 **무기 종류 묶음 × 강중약 + 특수 공격 전용 소리**로 만든다(사용자 승인 2026-11-02 — 묶음 규칙 · 파일 이름은 [VFXSFXGuide](VFXSFXGuide.md) 「1. 유닛 공격 사운드」 · 「SFX 파일」, 묶음 · 등급의 근거는 [UnitAttackProfile](UnitAttackProfile.md)). 같은 묶음 · 등급의 유닛은 **같은 파일**을 쓴다. **제작 진행 중** — 아래 「배정 파일」은 계획이고 「상태」가 지금 사실이다.
>
> 상태: **미제작** / **생성됨**(파일 있음, 보정 전) / **보정됨**(보정 도구 통과) / **청취 승인**(사용자가 그 칸에 쓰기로 결정) / **연결됨**(`SoundConfig` 칸에 들어감). 둘 이상이면 함께 적는다. *(2026-11-02 개편 — 종전 유닛별 파일명 · 비고 표는 이 절 끝 「종전 기록」에 보존)*

| 종족 | 유닛명 | 배정 | 배정 파일 | 상태 | 비고 |
|------|--------|------|-----------|------|------|
| Human | Pistoleer | 총기 중 | `sfx_gun_medium_attack.wav` | **생성됨(Claude 코드 제작, `ce1cd2f`) · 보정 기준 충족**(소리 구간 0.299초 · 피크 −16.30dBFS · RMS −26.00dB, 보정 도구 건식 `NoChange`) · 미연결 *(2026-11-30 — 직전 「미제작」)* | 게임 안 채택은 연결 때 청취로 정한다(사용자 판정은 「버튼 사운드정도로는 괜찮고」까지 — [코드 생성 에셋 시험 Plan 13절](../_Tasks/2026-11-29/10_47_procedural-asset-trial/Plan.md#13-result)). 옛 1차본은 삭제됨. `SoundConfig` 칸은 비어 있음(2026-11-03 정리 — 종전 「찾을 수 없음」 참조) |
| Human | Assault | 총기 약 | `sfx_gun_light_attack.ogg` | **제작·연결 완료** (2026-12-14, 사용자 청취 선택, OGG, `SoundConfig` 유닛 칸 연결) — gun-light-v1 | 연사 속 한 발 |
| Human | Sniper | 총기 강 | `sfx_gun_heavy_attack.ogg` | **제작·연결 완료** (2026-12-14, 사용자 청취 선택, OGG, `SoundConfig` 유닛 칸 연결) — gun-heavy-v2 | |
| Human | LittleKnight | 날붙이 약 | `sfx_blade_light_attack.ogg` | **제작·연결 완료** (2026-12-14, 사용자 청취 선택, OGG, `SoundConfig` 유닛 칸 연결) — blade-light-v4 (기존 샘플 `sfx_littleknight_attack.wav`는 미연결 파일로 남음) | 찌르고 휘두르는 2타 — 타격마다 같은 소리 |
| Human | SpearMan | 날붙이 중 | `sfx_blade_medium_attack.ogg` | **제작·연결 완료** (2026-12-14, 사용자 청취 선택, OGG, `SoundConfig` 유닛 칸 연결) — blade-medium-v6 (옛 wav 후보는 미연결 파일로 남음) | 창 찌르기 |
| Human | BattleAxe | 전용 | `sfx_battleaxe_attack.ogg` | **제작·연결 완료** (2026-12-14, 사용자 청취 선택, OGG, `SoundConfig` 유닛 칸 연결) — axe-swing-v3 | **큰 반원을 그리며 휘두르기**의 베는 소리 |
| Human | Tank | 전용(포격 공용) | `sfx_cannon_attack.wav` | 미제작 | 큰 전차포 느낌. CannonCart · Human 방어 타워와 같은 파일 |
| Human | CannonCart | 전용(포격 공용) | `sfx_cannon_attack.wav` | 미제작 | **단일 대상** 포격 *(2026-11-02 정정 — 종전 비고 「범위 포격음」)* |
| Spirit | EmberSpirit | 타격 중 | `sfx_strike_medium_attack.ogg` | **제작·연결 완료** (2026-12-14, 사용자 청취 선택, OGG, `SoundConfig` 유닛 칸 연결) — hit-medium-v7 (기존 샘플은 미연결 파일로 남음) | 불 몸, **근접 팔 내려치기** |
| Spirit | FlameSpirit | 타격 약 | `sfx_strike_light_attack.ogg` | **제작·연결 완료** (2026-12-14, 사용자 청취 선택, OGG, `SoundConfig` 유닛 칸 연결) — hit-light-v1 | 연속 주먹질 — 타격마다 같은 소리 |
| Spirit | InfernoSpirit | 전용 | `sfx_infernospirit_attack.wav` | 미제작 | 화염구 **발사**음. 차지(불덩이 모으기)는 무음 |
| Spirit | DustSpirit | 타격 중 | `sfx_strike_medium_attack.ogg` | **제작·연결 완료** (2026-12-14, 사용자 청취 선택, OGG, `SoundConfig` 유닛 칸 연결) — hit-medium-v7 | 바위 몸, 양손 내려치기 |
| Spirit | BoulderSpirit | 타격 강 | `sfx_strike_heavy_attack.ogg` | **제작·연결 완료** (2026-12-14, 사용자 청취 선택, OGG, `SoundConfig` 유닛 칸 연결) — hit-heavy-v4 (기존 샘플은 미연결 파일로 남음) | 바위 몸, **근접 팔 내려치기** |
| Spirit | QuakeSpirit | 전용 | `sfx_quakespirit_attack.wav` | 미제작 | 뛰어올라 땅 내려치기 |
| Spirit | TideSpirit | 타격 중 | `sfx_strike_medium_attack.ogg` | **제작·연결 완료** (2026-12-14, 사용자 청취 선택, OGG, `SoundConfig` 유닛 칸 연결) — hit-medium-v7 | EmberSpirit과 같은 팔 내려치기 |
| Spirit | StreamSpirit | 전용 | `sfx_streamspirit_attack.wav` | 미제작 | 물폭탄 발사 |
| Spirit | TorrentSpirit | 전용 | `sfx_torrentspirit_attack.wav` | 미제작 | 파도 발사 — 파도가 생기는 순간 |
| Transcendence | FoxMagician | 전용 | `sfx_foxmagician_attack.wav` | 미제작 | 차징된 구체 **발사**음. 차징은 무음 |
| Transcendence | BearGuard | 타격 강 | `sfx_strike_heavy_attack.ogg` | **제작·연결 완료** (2026-12-14, 사용자 청취 선택, OGG, `SoundConfig` 유닛 칸 연결) — hit-heavy-v4 (기존 샘플은 미연결 파일로 남음) | **나무 방패를 옆으로 휘둘러 때림** |
| Transcendence | LionKnight | 날붙이 중 | `sfx_blade_medium_attack.ogg` | **제작·연결 완료** (2026-12-14, 사용자 청취 선택, OGG, `SoundConfig` 유닛 칸 연결) — blade-medium-v6 (SpearMan과 같은 파일) | **장검** 연속 베기 2타 — 타격마다 같은 소리 |
| Transcendence | RhinoBreaker | 타격 강 | `sfx_strike_heavy_attack.ogg` | **제작·연결 완료** (2026-12-14, 사용자 청취 선택, OGG, `SoundConfig` 유닛 칸 연결) — hit-heavy-v4 | **제자리 복싱 훅** |
| Transcendence | EagleArcher | 타격 약(공용) | `sfx_strike_light_attack.ogg` — FlameSpirit과 같은 파일 | **제작·연결 완료** (2026-12-14, 사용자 청취 선택, OGG, `SoundConfig` 유닛 칸 연결) — hit-light-v1 (기존 샘플 `sfx_eaglearcher_attack.wav`는 미연결 파일로 남음) | **쏘는 순간 재생** — 착탄음이 아니다. 활 전용 파일은 만들지 않는다(사용자 결정 2026-11-03 「EagleArcher 약으로」). 기존 샘플을 언제 칸에서 바꿀지 · 파일을 지울지는 결정 없음 *(2026-11-03 갱신 — 종전: 배정 「활」, 배정 파일 「후보: 기존 `sfx_eaglearcher_attack.wav` · 아니면 `sfx_bow_attack.wav`」, 상태 「보정됨 · 연결됨(EagleArcher 칸)」, 비고 「발사음만. 기존 샘플(약 0.45초)은 활 상한 0.35초를 넘는다 — 쓸지 · 다시 만들지 청취 뒤」)* |
| Transcendence | RabbitTrickster | 날붙이 약 | `sfx_blade_light_attack.ogg` (LittleKnight와 같은 파일) | **제작·연결 완료** (2026-12-14, 사용자 청취 선택, OGG, `SoundConfig` 유닛 칸 연결) — blade-light-v4 | 단검 찌르기 |
| Transcendence | MushroomBomber | 전용 | `sfx_mushroombomber_attack.wav` | 미제작 | 독포자 투척 *(2026-11-02 정정 — 종전 비고 「포자 폭발음」)* |
| Transcendence | BloomFairy | 전용(힐 시전) | `sfx_bloomfairy_cast.wav` | 미제작(항목 없음) | **힐 시전 순간 1회** — 맑은 종소리 3~4음 + 꽃잎 바람. 아래 「유닛 특수 효과 사운드」의 힐 지속음과 다른 소리 *(2026-11-02 행 추가 — 종전 표에 없었음)* |

- 「후보」 칸의 기존 샘플 4종(EmberSpirit · BoulderSpirit · BearGuard · EagleArcher)은 같은 음량으로 보정한 뒤 다시 들어서 그 칸에 쓸지 정한다. *(2026-11-03: EagleArcher는 타격 약 공용으로 정해져 「후보」 칸이 없어졌다 — 남은 후보는 3종)* LittleKnight 샘플을 RabbitTrickster에도 쓸지, 같은 칸 안 재질 차이로 묶음을 나눌지도 청취 뒤 정한다.
- 「상태」의 「연결됨(○○ 칸)」은 **지금 그 유닛 칸에 개별 샘플이 들어 있다**는 뜻이며 묶음 배정이 끝났다는 뜻이 아니다.
- 원거리 유닛은 발사음만 만든다(착탄음 · 차징 소리 · 사망음은 이번 범위 밖). 특수 공격 전용 소리는 [사운드 규칙](../GameSystemRules/GameSystemRules_Sound.md) 규칙 13의 「우선」 소리다.
- 방어 타워 공격음(Human = `sfx_cannon_attack.wav`, RuneSpire = 전용 번개, VineTower = 보류)은 효과음 task 2단계 대상이다 — 타워 공격음 칸(`SoundConfig` 「타워 공격 SFX」, 건물 종류 + 종족 키)과 재생 경로(발사 VFX 바로 아래, 「우선」 소리)는 만들어졌고 칸이 비어 있어 지금은 무음이다([타워 개편 Plan 15절](../_Tasks/2026-11-02/15_48_tower-attack-presentation-restructure/Plan.md#15-implementation-and-user-test)). 2단계에서 새 행을 만들 때 클립과 볼륨을 함께 넣는다(새 행 볼륨 0 = 무음). *(2026-11-03 갱신 — 종전 「… 타워 공격음 칸 · 재생 경로가 먼저 만들어진다」)*

<details>
<summary>종전 기록 — 유닛별 파일명 · 비고 표 (2026-11-02 대체)</summary>

> 개편 전 원문이다. 비고 여러 칸이 실제 공격 방식과 다르다(위 표의 「정정」 표시). 현재 기준은 위 표와 [UnitAttackProfile](UnitAttackProfile.md)이다.

| 종족 | 유닛명 | 파일명 | 비고 |
|------|--------|--------|------|
| Human | Pistoleer | `sfx_pistoleer_attack.wav` | 권총 발사음 |
| Human | Assault | `sfx_assault_attack.wav` | 돌격소총 연사음 |
| Human | Sniper | `sfx_sniper_attack.wav` | 저격 발사음 |
| Human | LittleKnight | `sfx_littleknight_attack.wav` | 검 베는 소리 |
| Human | SpearMan | `sfx_spearman_attack.wav` | 창 찌르는 소리 |
| Human | BattleAxe | `sfx_battleaxe_attack.wav` | 도끼 내려치는 소리 |
| Human | Tank | `sfx_tank_attack.wav` | 포탄 발사음 |
| Human | CannonCart | `sfx_cannoncart_attack.wav` | 범위 포격음 |
| Spirit | EmberSpirit | `sfx_emberspirit_attack.wav` | 불 마법음 |
| Spirit | FlameSpirit | `sfx_flamespirit_attack.wav` | 화염 방출음 |
| Spirit | InfernoSpirit | `sfx_infernospirit_attack.wav` | 인페르노 폭발음 |
| Spirit | DustSpirit | `sfx_dustspirit_attack.wav` | 흙먼지 공격음 |
| Spirit | BoulderSpirit | `sfx_boulderspirit_attack.wav` | 바위 투척음 |
| Spirit | QuakeSpirit | `sfx_quakespirit_attack.wav` | 지진 광역음 |
| Spirit | TideSpirit | `sfx_tidespirit_attack.wav` | 물 튀기는 소리 |
| Spirit | StreamSpirit | `sfx_streamspirit_attack.wav` | 물줄기 소리 |
| Spirit | TorrentSpirit | `sfx_torrentspirit_attack.wav` | 급류 소리 |
| Transcendence | FoxMagician | `sfx_foxmagician_attack.wav` | 마법 섬광음 |
| Transcendence | BearGuard | `sfx_bearguard_attack.wav` | 강타음 |
| Transcendence | LionKnight | `sfx_lionknight_attack.wav` | 발톱 베는 소리 |
| Transcendence | RhinoBreaker | `sfx_rhinobreaker_attack.wav` | 돌진 충격음 |
| Transcendence | EagleArcher | `sfx_eaglearcher_attack.wav` | 화살 발사음 |
| Transcendence | RabbitTrickster | `sfx_rabbittrickster_attack.wav` | 단검 베는 소리 |
| Transcendence | MushroomBomber | `sfx_mushroombomber_attack.wav` | 포자 폭발음 |

</details>

#### 유닛 사망 사운드

| 종족 | 유닛명 | 파일명 | 비고 |
|------|--------|--------|------|
| Human | Pistoleer | `sfx_pistoleer_death.wav` | |
| Human | Assault | `sfx_assault_death.wav` | |
| Human | Sniper | `sfx_sniper_death.wav` | |
| Human | LittleKnight | `sfx_littleknight_death.wav` | |
| Human | SpearMan | `sfx_spearman_death.wav` | |
| Human | BattleAxe | `sfx_battleaxe_death.wav` | |
| Human | Tank | `sfx_tank_death.wav` | |
| Human | CannonCart | `sfx_cannoncart_death.wav` | |
| Spirit | EmberSpirit | `sfx_emberspirit_death.wav` | |
| Spirit | FlameSpirit | `sfx_flamespirit_death.wav` | |
| Spirit | InfernoSpirit | `sfx_infernospirit_death.wav` | |
| Spirit | DustSpirit | `sfx_dustspirit_death.wav` | |
| Spirit | BoulderSpirit | `sfx_boulderspirit_death.wav` | |
| Spirit | QuakeSpirit | `sfx_quakespirit_death.wav` | |
| Spirit | TideSpirit | `sfx_tidespirit_death.wav` | |
| Spirit | StreamSpirit | `sfx_streamspirit_death.wav` | |
| Spirit | TorrentSpirit | `sfx_torrentspirit_death.wav` | |
| Transcendence | FoxMagician | `sfx_foxmagician_death.wav` | |
| Transcendence | BearGuard | `sfx_bearguard_death.wav` | |
| Transcendence | LionKnight | `sfx_lionknight_death.wav` | |
| Transcendence | RhinoBreaker | `sfx_rhinobreaker_death.wav` | |
| Transcendence | EagleArcher | `sfx_eaglearcher_death.wav` | |
| Transcendence | RabbitTrickster | `sfx_rabbittrickster_death.wav` | |
| Transcendence | MushroomBomber | `sfx_mushroombomber_death.wav` | |
| Transcendence | BloomFairy | `sfx_bloomfairy_death.wav` | |

#### 유닛 특수 효과 사운드

> 사운드 규칙 15(VFX + SFX 쌍 호출)에 따라 위 **유닛 특수 효과 이펙트**와 대응한다. 현재 SFX 없음은 같은 규칙의 주석 명시 허용으로 보류한다.

| 종족 | 유닛명 | 파일명 | 비고 |
|------|--------|--------|------|
| Transcendence | BloomFairy | `sfx_bloomfairy_heal.wav` | **미제작** — `vfx_bloomfairy_heal`과 쌍. 1회음/반복음 여부 미정; 현재 결정 불필요. VFX 연동 시 SFX 없음 주석 명시로 보류. *(2026-11-02: 효과음 task가 만드는 BloomFairy 소리는 이 지속음이 아니라 힐 **시전 순간 1회** `sfx_bloomfairy_cast.wav`다 — 위 「유닛 공격 사운드」. 이 행은 그 task 범위 밖)* |

#### 건물 파괴 사운드

| 종족 | 건물명 | 파일명 | 비고 |
|------|--------|--------|------|
| Human | Castle | `sfx_castle_destroy.wav` | |
| Human | MiningPost | `sfx_miningpost_destroy.wav` | |
| Human | CannonTower | `sfx_cannontower_destroy.wav` | |
| Human | FlightFacility | `sfx_flightfacility_destroy.wav` | |
| Human | TechnicalLaboratory | `sfx_technicallaboratory_destroy.wav` | |
| Human | TrainingCamp | `sfx_trainingcamp_destroy.wav` | |
| Human | WarAcademy | `sfx_waracademy_destroy.wav` | |
| Human | Barracks | `sfx_barracks_destroy.wav` | |
| Human | Gunsmith | `sfx_gunsmith_destroy.wav` | |
| Human | Armory | `sfx_armory_destroy.wav` | |
| Human | WeaponForge | `sfx_weaponforge_destroy.wav` | |
| Human | Garage | `sfx_garage_destroy.wav` | |
| Human | VehicleBay | `sfx_vehiclebay_destroy.wav` | |
| Spirit | SpiritNexus | `sfx_spiritnexus_destroy.wav` | |
| Spirit | ManaRift | `sfx_manarift_destroy.wav` | |
| Spirit | RuneSpire | `sfx_runespire_destroy.wav` | |
| Spirit | MagicSpirit | `sfx_magicspirit_destroy.wav` | |
| Spirit | AstronomicalSpirit | `sfx_astronomicalspirit_destroy.wav` | |
| Spirit | FireSpire | `sfx_firespire_destroy.wav` | |
| Spirit | BlazeConduit | `sfx_blazeconduit_destroy.wav` | |
| Spirit | InfernoCore | `sfx_infernocore_destroy.wav` | |
| Spirit | AquaSpring | `sfx_aquaspring_destroy.wav` | |
| Spirit | TidalNexus | `sfx_tidalnexus_destroy.wav` | |
| Spirit | OceanicHeart | `sfx_oceanicheart_destroy.wav` | |
| Spirit | StoneMound | `sfx_stonemound_destroy.wav` | |
| Spirit | TerraForge | `sfx_terraforge_destroy.wav` | |
| Spirit | GaeaSanctum | `sfx_gaeasanctum_destroy.wav` | |
| Transcendence | ElderTree | `sfx_eldertree_destroy.wav` | |
| Transcendence | FungalNode | `sfx_fungalnode_destroy.wav` | |
| Transcendence | VineTower | `sfx_vinetower_destroy.wav` | |
| Transcendence | MistShrine | `sfx_mistshrine_destroy.wav` | |
| Transcendence | WillowShrine | `sfx_willowshrine_destroy.wav` | |
| Transcendence | AncientGrove | `sfx_ancientgrove_destroy.wav` | |
| Transcendence | PrimalAltar | `sfx_primalaltar_destroy.wav` | |
| Transcendence | PrimalDen | `sfx_primalden_destroy.wav` | |
| Transcendence | PrimalSanctuary | `sfx_primalsanctuary_destroy.wav` | |
| Transcendence | FeralAltar | `sfx_feralaltar_destroy.wav` | |
| Transcendence | FeralDen | `sfx_feralden_destroy.wav` | |
| Transcendence | FeralSanctuary | `sfx_feralsanctuary_destroy.wav` | |
| Transcendence | SporePatch | `sfx_sporepatch_destroy.wav` | |
| Transcendence | FloralNursery | `sfx_floralnursery_destroy.wav` | |

#### 건물 업그레이드 사운드

> 업그레이드 가능한 건물에만 적용. 해당하지 않는 항목은 삭제.

| 종족 | 건물명 | 파일명 | 비고 |
|------|--------|--------|------|
| Human | Castle | `sfx_castle_upgrade.wav` | |
| Human | MiningPost | `sfx_miningpost_upgrade.wav` | |
| Human | CannonTower | `sfx_cannontower_upgrade.wav` | |
| Human | FlightFacility | `sfx_flightfacility_upgrade.wav` | |
| Human | TechnicalLaboratory | `sfx_technicallaboratory_upgrade.wav` | |
| Human | TrainingCamp | `sfx_trainingcamp_upgrade.wav` | |
| Human | WarAcademy | `sfx_waracademy_upgrade.wav` | |
| Human | Barracks | `sfx_barracks_upgrade.wav` | |
| Human | Gunsmith | `sfx_gunsmith_upgrade.wav` | |
| Human | Armory | `sfx_armory_upgrade.wav` | |
| Human | WeaponForge | `sfx_weaponforge_upgrade.wav` | |
| Human | Garage | `sfx_garage_upgrade.wav` | |
| Human | VehicleBay | `sfx_vehiclebay_upgrade.wav` | |
| Spirit | SpiritNexus | `sfx_spiritnexus_upgrade.wav` | |
| Spirit | ManaRift | `sfx_manarift_upgrade.wav` | |
| Spirit | RuneSpire | `sfx_runespire_upgrade.wav` | |
| Spirit | MagicSpirit | `sfx_magicspirit_upgrade.wav` | |
| Spirit | AstronomicalSpirit | `sfx_astronomicalspirit_upgrade.wav` | |
| Spirit | FireSpire | `sfx_firespire_upgrade.wav` | |
| Spirit | BlazeConduit | `sfx_blazeconduit_upgrade.wav` | |
| Spirit | InfernoCore | `sfx_infernocore_upgrade.wav` | |
| Spirit | AquaSpring | `sfx_aquaspring_upgrade.wav` | |
| Spirit | TidalNexus | `sfx_tidalnexus_upgrade.wav` | |
| Spirit | OceanicHeart | `sfx_oceanicheart_upgrade.wav` | |
| Spirit | StoneMound | `sfx_stonemound_upgrade.wav` | |
| Spirit | TerraForge | `sfx_terraforge_upgrade.wav` | |
| Spirit | GaeaSanctum | `sfx_gaeasanctum_upgrade.wav` | |
| Transcendence | ElderTree | `sfx_eldertree_upgrade.wav` | |
| Transcendence | FungalNode | `sfx_fungalnode_upgrade.wav` | |
| Transcendence | VineTower | `sfx_vinetower_upgrade.wav` | |
| Transcendence | MistShrine | `sfx_mistshrine_upgrade.wav` | |
| Transcendence | WillowShrine | `sfx_willowshrine_upgrade.wav` | |
| Transcendence | AncientGrove | `sfx_ancientgrove_upgrade.wav` | |
| Transcendence | PrimalAltar | `sfx_primalaltar_upgrade.wav` | |
| Transcendence | PrimalDen | `sfx_primalden_upgrade.wav` | |
| Transcendence | PrimalSanctuary | `sfx_primalsanctuary_upgrade.wav` | |
| Transcendence | FeralAltar | `sfx_feralaltar_upgrade.wav` | |
| Transcendence | FeralDen | `sfx_feralden_upgrade.wav` | |
| Transcendence | FeralSanctuary | `sfx_feralsanctuary_upgrade.wav` | |
| Transcendence | SporePatch | `sfx_sporepatch_upgrade.wav` | |
| Transcendence | FloralNursery | `sfx_floralnursery_upgrade.wav` | |

#### 건물 특수 효과 사운드

> 사운드 규칙 15(VFX + SFX 쌍 호출)에 따라 위 **건물 특수 효과 이펙트**와 1:1로 대응한다.
> MistShrine 물안개 힐은 **2026-08-12 기준 로직·UI 구현 완료**(2026-11-25 멀티 검증 PASS — 종전 「멀티 미검증」)이지만, 아래 사운드는 **여전히 모두 미제작**이다.

| 종족 | 건물명 | 파일명 | 비고 |
|------|--------|--------|------|
| Transcendence | MistShrine | `sfx_mistshrine_mist_cast.wav` | **미제작** — 물안개 시전음(1회). `vfx_mistshrine_mist_cast`와 쌍 |
| Transcendence | MistShrine | `sfx_mistshrine_mist_loop.wav` | **미제작** — 물안개 지속 환경음(루프). `vfx_mistshrine_mist_loop`와 쌍, 물안개 소멸 시 함께 정지 |

#### UI 사운드

| 사운드 | 파일명 | 비고 |
|--------|--------|------|
| 버튼 클릭 | `sfx_ui_button_click.wav` | **생성됨(Claude 코드 제작, `Audio/SFX/UI/`, `ce1cd2f`) · 보정 기준 충족**(소리 구간 0.088초 · 피크 −10.07dBFS · RMS −26.00dB, 건식 `NoChange`) · **청취 1차 괜찮음**(「사운드도 버튼 사운드정도로는 괜찮고」) · **미연결** — UI 효과음은 지금 재생 자리가 없다(같은 Task Research 3-3). [Plan 13절](../_Tasks/2026-11-29/10_47_procedural-asset-trial/Plan.md#13-result) *(2026-11-30)* · **2026-12-14 갱신: UI 세트4(돌/금속 중세풍) `sfx_ui_button_click.ogg` 제작·연결 완료** (Login 씬 AudioManager `_uiSoundEntries` ButtonClick, 볼륨 0.8, 씬의 모든 Button에 클릭음 자동 연결. 옛 wav는 미연결 상태로 파일만 남음) · **2026-12-14 교체: ui-soft-v1(부드러운 팝)으로 교체** (세트4 돌/금속이 게임과 어울리지 않아 사용자 결정으로 교체, 같은 경로 `sfx_ui_button_click.ogg` 유지, 클릭 볼륨 0.35) |
| 버튼 확인 | `sfx_ui_button_confirm.ogg` | **제작·연결 완료** (2026-12-14, UI 세트4 돌/금속 중세풍, `Audio/SFX/UI/`, Login 씬 AudioManager `_uiSoundEntries` ButtonConfirm, 볼륨 0.9) · **2026-12-14 교체: ui-soft-v1(부드러운 팝)으로 교체** (같은 경로 유지) |
| 버튼 취소 | `sfx_ui_button_cancel.ogg` | **제작·연결 완료** (2026-12-14, UI 세트4 돌/금속 중세풍, `Audio/SFX/UI/`, Login 씬 AudioManager `_uiSoundEntries` ButtonCancel, 볼륨 0.8) · **2026-12-14 교체: ui-soft-v1(부드러운 팝)으로 교체** (같은 경로 유지) |
| 패널 열기 | `sfx_ui_panel_open.wav` | |
| 패널 닫기 | `sfx_ui_panel_close.wav` | |
| 오류/불가 | `sfx_ui_error.wav` | |
| 골드 획득 | (연결 안 함) | **연결하지 않음** (2026-12-14 사용자 결정 — 골드는 매초 들어와 소리가 시끄러움. 파일도 배치하지 않음) |
| 타이머 완료 | (연결 안 함) | **연결하지 않음** (2026-12-14 사용자 결정. 파일도 배치하지 않음) |

#### 타일 점령 사운드

| 사운드 | 파일명 | 비고 |
|--------|--------|------|
| 타일 점령 | `sfx_tile_capture.wav` | |

#### 배경음악 (BGM)

| 상황 | 파일명 | 비고 |
|------|--------|------|
| 로그인(타이틀) | `bgm_login.ogg` | **제작·연결 완료** (2026-12-13, 다크 신스 앰비언트 v6, 64초 루프, `Audio/BGM/`, SoundConfig `_loginBgm`, 스트리밍) |
| 전투 | `bgm_battle_1.ogg` · `bgm_battle_2.ogg` | **제작·연결 완료** (2026-12-14, 둔탁한 중저음 타악 위주 2곡 교대 재생 — 1: 촘촘한 타악 v9 73.8초, 2: 북+저음 신스 v10 70초. `Audio/BGM/`, SoundConfig `_battleBgm`/`_battleBgmAlt`, 스트리밍, 곡 끝 크로스페이드로 다음 곡) |
| 서든데스 | `bgm_suddendeath_1.ogg` · `bgm_suddendeath_2.ogg` | **제작·연결 완료** (2026-12-14 제작, 2곡 교대 — 1: 풍부한 전쟁 북 v3b 69.8초, 2: 전투 고조형 v3d 68.6초. SoundConfig `_suddenDeathBgm`/`_suddenDeathBgmAlt`. 2026-12-17 판정 2단계에서 서든데스 진입 이벤트 구독으로 `AudioManager.PlaySuddenDeathBgm()` 전환 연결) |
| 로비 | `bgm_lobby.ogg` | **제작·연결 완료** (2026-12-13, 밝은 행진풍 v5, 68.6초 루프, `Audio/BGM/`, SoundConfig `_lobbyBgm`, 스트리밍) |
| 승리 | `bgm_victory.ogg` | **제작·연결 완료** (2026-12-14, 오케스트라 팡파레 v1, 34.3초 루프, `Audio/BGM/`, SoundConfig `_victoryBgm`, 스트리밍. `OnGameEnd`에서 로컬 승리 판정 시 재생) |
| 패배 | `bgm_defeat.ogg` | **제작·연결 완료** (2026-12-14, 피아노 단독 v3, 43.6초 루프, `Audio/BGM/`, SoundConfig `_defeatBgm`, 스트리밍. `OnGameEnd`에서 로컬 패배 판정 시 재생) |

#### 환경 효과음 (Ambient)

| 환경 | 파일명 | 비고 |
|------|--------|------|
| 전장 환경음 | `amb_battlefield.ogg` | **제작·연결 완료** (2026-12-14, 전장 먼 소리 amb-v2, 30초 루프, `Audio/Ambient/`, SoundConfig `_battleAmbient` 볼륨 0.25, 전투/서든데스 중 BGM 아래 은은하게 재생, 스트리밍) |
| 바람 | `amb_wind.wav` | 루프 |

#### 게임 이벤트 사운드

| 이벤트 | 파일명 | 비고 |
|--------|--------|------|
| 게임 시작 | `sfx_game_start.wav` | |
| 승리 | `sfx_game_victory.wav` | |
| 패배 | `sfx_game_defeat.wav` | |

---

## Ⅲ. 보류 (On Hold)

> 현재 제작하지 않으며, 추후 필요 시 제작 예정으로 이동.

### VFX 보류

| 카테고리 | 대상 | 비고 |
|---------|------|------|
| 유닛 피격 이펙트 | 전 유닛 | 추후 추가 예정 |
| 유닛 생산 완료 이펙트 | - | 추후 추가 예정 |
| 건물 건설 이펙트 | 전 건물 | 추후 추가 예정 |

### SFX 보류

| 카테고리 | 대상 | 비고 |
|---------|------|------|
| 유닛 피격 사운드 | 전 유닛 | 추후 추가 예정 |
| 유닛 생산 완료 사운드 | - | 추후 추가 예정 |
| 건물 건설 사운드 | 전 건물 | 추후 추가 예정 |
