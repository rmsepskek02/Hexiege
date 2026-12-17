# Hexiege - 작업 로드맵

**문서 역할**
- **목적·질문:** 남아 있는 일의 우선순위·선행 조건·보류 결정을 관리한다.
- **포함:** 미완·추후 검토·결정 필요 항목과 필요한 최소 현재 경계.
- **제외·담당:** 현재 구현은 [현황](PROJECT_STATUS.md), 개별 유닛 후속은 [Matrix](Assets/UnitCombatAssetMatrix.md), 완료 결과는 [작업 이력](WORK_HISTORY.md).
- **원본·참조:** 미완 작업 목록 원본. 기획·기술·값의 답은 각 원본을 참조한다.
- **갱신:** 항목 완료·보류·우선순위 결정 때 본문을 갱신한다. 닫힌 항목의 고유 경위는 이력으로 보존하고 완료 보고를 쌓지 않는다.

## 관리 범위와 선행 결정

이 문서는 실제 미완·보류·우선순위를 관리한다. 과거 조사 잔여는 착수 시 현행과 대조하며 당시 건수를 현재 건수로 사용하지 않는다. 구현·개별 수용은 [Status](PROJECT_STATUS.md)·[Matrix](Assets/UnitCombatAssetMatrix.md), 당시 긴 경위는 [보존 원문](History/ImplementationVerificationHistory.md#role-maintenance-20261016-r2-management-roadmap)을 따른다.

- 밸런싱과 Human/Spirit/Transcendence AI 시나리오는 묶어서 추후 별건으로 검토한다. 고정 시작 골드·채굴소 가정과 현행 맵 경제의 차이도 그 범위다.
- 낮은 우선 추가 기획은 보류를 유지한다. 완료 수용을 오래된 미주입/미구현 표기로 되돌리거나 새로운 전면 재테스트를 만들지 않는다.

## 전투·유닛 후속

| 우선 | 남은 일·경계 | 기준 |
|---|---|---|
| P0 | B3 이동·C1 회차·C2 결과·C3 표현의 통합 범위: 전체25종·역할교대·Legacy rollback·단일 emitter/구조 이행. 개별 focused 수용을 유지하며 전체 완료/Legacy 제거와 구별 | Matrix의 전역 이행 축 |
| 개별 우선 유지 | 실제 연결·marker·VFX·사용자 수용/미관측 후속 | [Matrix 현행 목록](Assets/UnitCombatAssetMatrix.md)만 사용. 옛 신규16종 등록/Quake 미주입·실기대기 목록은 폐기된 당시 목록 |
| 별건 후속 | BattleAxe 경기에서 관찰된 심한 렉의 재현·계측·원인 분석 | 사용자 지시로 타이밍 교정과 분리. 원인 미확정 |
| 후속 | 멀티 원거리 facing의 공통 경로·기존 근접 영향 확인 | 기존 보류. 새로운 원인 확정이나 수용 취소는 아님 |
| 🟢 낮음 (**미착수** — 2026-10-15 등록, 이전 작업에서 사용자가 미룬 항목 모음) | **VFX 후속 ② 남은 VFX 작업 묶음** — (a) MushroomBomber 트레이서 **포물선 궤적**(현재 직선 비행 `TracerProjectile.cs` 161행 `Lerp` — [08_12 Plan](_Tasks/2026-10-09/08_12_mushroombomber-vfx-split/Plan.md) 5절 4번) · (b) 새 VFX의 **SFX**(화상·독·힐 상태 이펙트·RuneSpire/버섯 착탄·InfernoSpirit/FoxMagician **차지 SFX**(2026-10-19 사용자 결정으로 추후 — [Task 3절](_Tasks/2026-10-19/11_09_charge-unit-launch-timing/Research.md)) — 현재 `EffectManager.cs` `Sound15:` 주석대로 미제작, `GameSystemRules_Sound.md` 규칙 15) · (c) **미연결·제작 예정 VFX**(목록의 단일 소스는 [VFXSFXList](Assets/VFXSFXList.md) 「2026-10-14 실측 연결 상태」 블록 — 이 행에 사본을 두지 않는다). 상태 이펙트 프리셋 값 미세 조정은 사용자 데이터 작업이라 이 행에 넣지 않는다 | 분야: 에셋/표현 · 규모: 중 |
| 🟡 중간 (**미착수 · 기록만** — 2026-10-27 사용자 요청) | **지속 효과 이펙트(화상·독·힐) 가시성 강화.** 사용자 요청 원문: 「후속 작업으로 지속 효과를 부여하는 이펙트들(화상·독·힐)을 눈에 띄게 만드는 작업을 할 수 있도록 기록해줘」(직전 04:15 실기 소감 「세 가지 이펙트 모두 전체적으로 눈에 띄는 느낌은 아님, 지금 상태로도 사용 가능」). **현재 상태(코드·에셋 확인):** 화상 = v2 `vfx_infernospirit_burn_v2.prefab`(PS 5개, 몸 둘레 방출), 독 = `vfx_mushroombomber_poison.prefab`, 힐 = `vfx_bloomfairy_heal.prefab`. 프리셋 `Scale Multiplier` 화상 1 · 독 2 · 힐 2, 위치 보정 0. 폭 맞춤·카메라 쪽 당김 옵션은 코드에 있으나 세 프리셋 모두 꺼짐(`EffectPreset.cs` 「Recipient Width Fit」·「Recipient View Pull」). 크기는 `UnitEffectConfig` 크기 표의 키 기반 균등 배율. **후보 방향 [제안 — 미결정]:** (a) 색·밝기 대비(배경·유닛 색과 구별되게) · (b) 프리셋 배율 조정(데이터만) · (c) 발밑 링/글로우 표시 · (d) 효과가 걸리는 시작 순간 강조. **연계 후보:** 독·힐 v2화(사용자 「화상 결과 좋으면 독·힐도 적용 검토」) · Shape 반경을 몸통 반경에 맞추는 코드(넓은 유닛에서 불꽃 원이 몸통 안쪽에 머무는 문제 — 가정 계산) · 옛 화상 프리팹 `vfx_infernospirit_burn.prefab` 삭제(사용자 승인 뒤, guid `32b8d45a8ebc4984485a467f6b7cbda3` 참조 0 재확인 — 2026-10-27 에셋·코드 참조 0) · 사망 뒤 몸 없이 불이 1초 남짓 남는 현상(H2 — 사용자 언급 없음). 🔴 둘레 방출 프리팹에 폭 맞춤을 켜면 Shape를 덮어쓴다(VFXSFXGuide 「코드 계약」 2번). 단일 소스: [Research 11-7 · 13-7](_Tasks/2026-10-26/18_34_status-effect-width-fit/Research.md#13-7-남은-후속-이-task-범위-밖--기록만) · 제작 계약 [VFXSFXGuide](Assets/VFXSFXGuide.md) | 분야: 에셋/표현 · 규모: 중 · 표현 전용(피해·DoT·서버 판정 무관) |
| 🟡 중간 (**진행 중** — 2026-11-03 등록) | **유닛 · 타워 공격 효과음 묶음 재편 — 남은 일.** (1) 1-D 프롬프트 작성(진행) → 1-E 생성 · 보정 · 청취 · `SoundConfig` 연결(기존 샘플 재청취와 보정 도구 길이 경고 실기 확인 포함, 전용 소리 연결 때 「우선 재생」 켜기). *(2026-11-30: 총기 중 · 날붙이 중 2개는 Claude 코드 제작으로 생성 · 보정 기준 충족 · 미연결 — 청취 채택 · 연결은 남음, [VFXSFXList](Assets/VFXSFXList.md) 「유닛 공격 사운드」)* (2) **큰 전투 청취 테스트** — 같은 클립 다수 · 여러 소리 혼합 · 장시간 · 우선 끊기. 사용자 결정 「SFX를 여러 가지 추가한 뒤에 해 봐도 된다」 — 그 전까지 새 동시 재생 판단은 실기 미검증. (3) (2) 통과 뒤 최종 정리: AudioManager의 주석 처리된 옛 코드 삭제 · 꺼 둔 VFX 프리팹 AudioSource 4개 삭제 · 1회성 메뉴 `Hexiege/Setup/SFX Tiering - Apply One-time Asset Changes` 퇴역(WORKFLOW [4] · [5-2]). (4) 순서: ② 타워 표현 · 소리 개편(**완료 2026-11-03** — [타워 Plan 15절](<_Tasks/2026-11-02/15_48_tower-attack-presentation-restructure/Plan.md#15-implementation-and-user-test>); 최종 삭제 뒤 회귀 스위트 재실행도 PASS — 사용자 보고) → ③ VineTower 공격 VFX — 지면 분출 재생 자리는 있고 VineTower 프로필 행만 채우면 된다, **덩굴 모델은 Unity AI 크레딧 소진으로 보류**(사용자 2026-11-03) → ④ 효과음 2단계 타워 공격음 연결 — `SoundConfig` 타워 공격 SFX 칸에 Human · RuneSpire 클립 + 볼륨(칸 · 재생 자리는 ②가 만들었다). *(2026-11-03 갱신 — 직전 「(4) 순서: ② 타워 표현 · 소리 개편 → ③ VineTower 공격 VFX — … 보류 … → ④ 효과음 2단계 타워 공격음 연결.」)* 단일 소스: [Plan 17절](<_Tasks/2026-11-02/13_39_unit-attack-sfx-tiering/Plan.md#17-stage1-user-test>) · [VineTower Plan](_Tasks/2026-11-02/14_40_vinetower-attack-design/Plan.md) | 분야: 사운드/에셋 · `GameSystemRules_Sound.md` 규칙 13(본문 변경 없음) |

## 네트워크·경기 흐름

| 우선 | 남은 일·선행/미결 |
|---|---|
| 높음 | GameProtocolVersion/build 호환: matchmaking 동일 버전·pre-Relay·NGO 승인/거절·reconnect 검증·업데이트 UX. MapVersion2는 canonical 형식 식별이며 전역 호환을 대신하지 않음 |
| 높음 · 다음 작업 (인게임 이탈 2단계 — 2026-12-07 갱신) | **경기 결과 서버 확정 · 전적 기록.** 방식 = **UGS Cloud Code가 양쪽 기기의 결과 보고를 대조해 확정**(사용자 결정 「서버 검증 방식 — 양쪽 보고를 Cloud Code가 대조」, Firebase Functions `completeMatch` 계획을 대체 — [TDD](TechnicalDesignDocument.md) 「Firebase Functions 예정 기능」). 범위: 랜덤 매칭만(재경기 포함, 싱글·커스텀 제외) · 서버가 결과를 확정하고 근거(끊김 시작 상대 시간 · 인터넷 확인 실패 · 앱 정지 기록 · 성 파괴 시각 · 종료 사유)를 대조해 「끊긴 쪽 패배」 적용 — 1단계에 남은 결과 엇갈림(끊긴 지 1~3초 사이 성 파괴 · Relay 경로만 끊김 · 양쪽 동시 오프라인)을 여기서 확정 · 다음 로비 진입 때 「지난 경기 결과」 팝업(끊긴 쪽 화면은 승패 글자가 없으므로) · 게스트 랭킹 제외 · 경기 기록 저장·활용 · 비정상 종료(진행 중 표시)의 다음 실행 처리 · 서버 위조 방지. 프로필의 전적/랭킹 표시 구현과 별개. 규칙 [Network](GameSystemRules/GameSystemRules_Network.md) 규칙1, 1단계 결과 [Plan 14절](<_Tasks/2026-11-26/10_31_ingame-leave-judgment/Plan.md#14-qa-수정마무리-2026-12-07>) *(종전 「높음·별건 | 전적 쓰기 연결·상황별 승패·비정상 종료의 다음 실행 처리·서버 위조 방지 …」. 「게스트 랭킹 제외 · 경기 기록 저장·활용」은 메인 세션 전달 항목 — 2026-12-08 「활용」 추가)* |
| 높음 (2026-12-07 등록) | **인게임 이탈 판정 3차 · QA 수정 실기 확인.** 1단계는 사용자 결정 「코드상으로 qa 시켜서 검증하고 넘어가」로 정적 QA만으로 닫았다. 남은 것: Unity 컴파일, 3차 빌드 1회차 S5~S8·S10(띠 0줄), C1·C2 성 파괴(끊은 뒤 3초 이상), BUG-1 재현(Client 5초 백그라운드 + Host 성 파괴), 2회차(실기기 Client) 전체, 화면 모습. 주석으로 남긴 옛 코드 X-1~X-7은 2026-12-08 삭제 완료(실행 코드 차이 0 — 남은 확인의 Unity 컴파일에 함께 포함) *(종전 「최종 삭제 시점은 사용자 결정」)*. 목록 [Testcase](<_Tasks/2026-11-26/10_31_ingame-leave-judgment/Testcase.md>) 재QA 「실기 없이는 판정 불가한 항목」 · [Plan 14-4](<_Tasks/2026-11-26/10_31_ingame-leave-judgment/Plan.md#14-4-마무리-결정과-검증-수준>) |
| 중간 · 별도 작업 (2026-12-07 등록 — 사용자 보류 결정) | **멈출 수 있는 게임 시계 재설계.** 끊긴 Host 기기는 게임이 계속 돌아(자동 전투) 성 파괴 없이 15초 안에 복구하면 그 이득이 남는다. 「Host가 끊기면 Host 게임도 멈춘다」를 하려면 Unity 시간(이동·생산·전투 틱)과 네트워크 공용 시계(투사체·착탄 예약·파도)를 섞어 쓰는 구조를 먼저 바꿔야 해 별도로 보류했다. 근거 [Plan 13-3](<_Tasks/2026-11-26/10_31_ingame-leave-judgment/Plan.md#13-3-host-게임-정지를-하지-않는-이유--게임-시계-재설계-보류>) |
| 중간 · **도입 중** (2026-12-07 등록 · 2026-12-08 착수) | **Unity Multiplayer Play Mode(MPPM) 도입.** 에디터 한 대에서 가상 플레이어로 멀티 테스트를 반복한다. 코드 작성 완료(가상 플레이어별 UGS 프로필 · 로그 파일 분리) — 남은 것: 사용자 Unity 실행(패키지 해석 · 컴파일 · 의존 버전 확인)과 [Plan §6](_Tasks/2026-12-08/04_25_mppm-adoption/Plan.md) 테스트, 통과 후 진단 로그 존속 · MPPM 사용 절차(강제 실패 플래그 주의 포함)를 둘 상시 문서 결정. 인터넷 끊김 · 백그라운드 · 고지연 · Google 로그인은 MPPM으로 대신할 수 없어 실기 유지. *(2026-12-08 — 종전 「개발용 끊김 흉내 도구 또는 Unity Multiplayer Play Mode 검토 … 착수·범위 미정」. 끊김 흉내 도구는 사용자가 쓰지 않기로 해 이 행에서 뺐다(메인 세션 전달))* |
| 결정 필요 | Host/Client 종료 비대칭의 Client 판정 범위. 종료 일관성에 Relay 승계·경기 계속하기를 필수로 요구하지 않음 |
| 낮음·미확정 | 인게임 재접속·상태 전체 복원. Host 이탈의 Relay/Lobby 수명·승계 방침과 복구 범위가 선행.120초는 보류 제안이며 결과화면 이탈/기존 유예 제거와 다른 값 |
| 중간·별건 | Relay 경로 장애 처리. 고의 승패 위조 검증과 구별하며 무효 경기 처리안은 미확정. 인게임에서 Relay 경로만 끊겨 양쪽이 승리를 주장하는 경우의 결과 확정은 위 2단계 행 범위 *(2026-12-07)* |
| 중간·미결 | NetworkStatusUI 배치·핑/이탈 팝업 필요성·RTT 활용 여부. 착수 때 현재 배치 상태 확인. *(2026-12-07: 인게임 이탈 판정 작업 중 범위 밖 발견으로 다시 확인 — 스크립트가 씬·프리팹 어디에도 배치돼 있지 않다([측정 Research 2절](_Tasks/2026-11-26/05_28_ingame-disconnect-measure/Research.md)). 인게임 지연 화면은 이 UI가 아니라 새 덮개·띠가 맡는다)* |
| 중간 · **구현 완료 · 미검증** (2026-12-07 등록 · 2026-12-17 구현) | **로그인 중 인터넷 연결이 없을 때 안내.** 2026-12-17 구현(`956814a` 씬 · `db75c55` · `9a413cf`): 인터넷 문제면 Firebase · UGS 단계 모두 「네트워크 설정을 확인하고 다시 시도하세요」 팝업(자동 로그인은 확인 시 다시 시도, 버튼 로그인은 화면 유지), Google · 이메일 계정의 「그 외」 실패(UGS 연결 · 닉네임 읽기 실패)는 닉네임 화면 대신 「로그인 중 문제가 생겼어요」 팝업. **남은 것: Unity 컴파일과 휴대폰 테스트(T1~T6 · T10), 로그 확인(`Cause=Network` 여부), 통과 뒤 진단 로그 `[LOGIN-OFFLINE]` 존속 결정.** 규칙 [Auth](AuthSystemRules.md) 오류 처리 규칙 1 · 3, 상세 [Plan](<_Tasks/2026-12-17/11_17_login-offline-notice/Plan.md>) 11~13절 *(2026-12-17 갱신 — 종전 행 원문: / 중간 · 범위 밖 발견 (2026-12-07 등록 — 메인 세션 전달, 사용자 「추천대로 진행해」) / **로그인 중 인터넷 연결이 없을 때 안내 부족 (닉네임 화면에서 진행 불가).** 인게임 이탈 판정 작업 중 발견. 원인(메인 세션 전달 — 실기기 로그): UGS 익명 로그인 단계의 DNS 실패(`Cannot resolve destination host`)이며, 사용자가 와이파이를 다시 연결하자 진행됐다. 인터넷이 없을 때 그 사실을 안내하지 않아 화면이 멈춘 것처럼 보인다. 사용자 지시(2026-12-08): 「로그인 과정중 인터넷 연결이없는경우 안내부족한건 넣어야해」. 규칙 원본은 [Auth](AuthSystemRules.md) *(2026-12-08 갱신 — 종전 제목 「로그인 실패 시 닉네임 화면에서 진행할 수 없는 UX」, 종전 문구 「재현 조건·원인은 이 문서 작성 시점에 문서로 확인하지 못했다 — 착수 때 재현부터」)* /)* |
| 중간·이월 | 끊긴 당사자를 구분하는 화면 문구. 연결 정리 뒤 표시 가능 상태와 판정 계층의 존재가 미확인 |
| 높음 | 경기 종료 UI의 남은 관측: ShowResult 삭제 뒤 재검증, 매초 상태 줄 성능/깜빡임, 최초 실패 모달 z-order. 기존 단계1~10 구현·수용은 유지 |
| 중간·추후 | 정상 퇴장 통보의 상대 수신/도달 확인 없이 나갈 가능성 검토. 사용자 지시로 뒤로 미룸 |
| 관측 미확인 | 맵 폴백·자연 실패·복구·timeout/재전송/씬 gate의 미관측 경로. 기존 강제 실패 화면 수용과 구별 |
| 중간 | 멀티 건설/생산 실패 RPC의 UI 피드백 |
| 관찰 중 | 매치메이킹404 수정 뒤 간헐 재현·Host/Client 연결과 RelayJoinCode 대기 경계. 레거시 비활성 코드 삭제는 기존 확인 조건 충족 뒤 판정 |
| 환경 확인 | UGS OIDC 제공자/실계정 브릿지의 환경 설정·연결 범위 |
| 별도 미관측 | 게스트 재실행 닉네임 유지는 UI후속 사용자 확인으로 닫힘. 재실행 전후 전적 상세 보존・실계정 진행도/익명 이전 진행도 미승계・명시logout새guest새닉・취소 경쟁/역할교환은 별도이며 UI완료를 막는 gate가 아님. 기존 랜덤 매칭3단계 수용도 반복 필수검사로 남기지 않음. [UI 확인 범위](_Tasks/2026-10-19/15_41_ui-layout-audit/Research.md#ui-layout-implementation-acceptance-20261023)·[매칭 근거](_Tasks/2026-10-20/12_19_matchmaking-environment-diagnosis/Research.md#13-랜덤-매칭-세-단계-사용자-수용-완료--2026-10-21) |

제품 조건은 [네트워크 규칙](GameSystemRules/GameSystemRules_Network.md)·[경기 운영](GameSystemRules/GameSystemRules_MatchFlow.md), 구현 구조는 [네트워크 TDD](TechnicalDesignDocument_Network.md), 화면 조건은 [경기 흐름 UI](GameSystemRules/GameSystemRules_MatchFlowUI.md)에서 확인한다. 판정 시계·맵 응답·UI countdown·재접속 대기는 서로 다른 책임이다.

## 기획·경제·콘텐츠·UI

| 우선 | 남은 일·보류 |
|---|---|
| 추후 별건 | 밸런싱+AI 시나리오 통합 재검토. 현재 값은 [Stats](StatsReference.md)만 참조하고 이곳에 값/DPS/쿨다운 사본을 두지 않음. 지원 스킬 수치 절(StatsReference)은 지금 만들지 않고 이 밸런싱 작업 때 만든다 — 그때까지 임시값은 [스킬 규칙](GameSystemRules/GameSystemRules_Skills.md) 「스킬 메커니즘 타입」의 메커니즘별 수치 문장(규칙 13 「수치」 등)과 셋업 도구 값 표에 있다 *(2026-11-26 추가 — 사용자 「다 추천대로 정리해서 병합푸시도해」, [물결의 가호 후속 정리 Plan](<_Tasks/2026-11-26/08_16_tide-blessing-followup-cleanup/Plan.md>))*. |
| 중간·밸런싱과 함께 | 맵 광산 수가 정한 InitialGold를 실제 시작 자원에 연결. 생성·전송값과 실제 소비를 구분하고 현재 개발값을 버그/출시 확정값으로 해석하지 않음 |
| 실측/미완 | NGO 실효 페이로드·Relay MTU와 경로 완전 차단 대응. 최초/재경기 UI 완료를 다시 열지 않음 |
| 기존 세부 검증 | AI 반응R1~R3·3종족 무작위 선택의 기존 미확인 범위. 핵심 흐름의 과거 확인과 시나리오 재설계는 별개 |
| 별도 경계 | 최종10행 랭킹 높이·배치 사용자 확인까지 완료돼 UI후속의 해당 확인은 닫힘. 제품/통합기록의 로컬main FF는69b5e5c4까지 완료·push 없음. 빌드 완료/설치/실행의 에이전트 직접 관측과 장문·전체기기글자/터치/SafeArea는 별도이며 새 필수 반복관문으로 추가하지 않음. 과거 HUD-007/SET-004/SET-007/END-001/MULTI-END-002 전체수용으로 확대하지 않음. [최신 범위](_Tasks/2026-10-19/15_41_ui-layout-audit/Research.md#ui-layout-implementation-acceptance-20261023) |
| 후속 (2026-11-30 등록 — 코드 생성 에셋 시험 뒤 사용자 결정) | **Claude 코드 제작 경로의 남은 일.** (1) **메테오 예고 — `vfx_meteor_fall` 파생 예고 전용 프리팹 별도 작업:** fall을 복사해 운석 레이어 3개를 지우고 「발동 VFX」 칸에 넣는다. fall 링 3층도 바닥에 눕힌 층이라 보이는 폭 ÷ √2 영향 가능 — 작업 때 크기를 잰다. 착탄 `vfx_meteor_impact` 연결(「착탄 VFX」 칸)도 함께 검토. (2) **BGM 단순 제작 시도** — 사용자 「특별한 bgm 아니고 단순해도 괜찮으니 제작시도해볼거야」. (3) **다른 VFX의 Claude 코드 제작 추가 시험** — 「다음에 다른 vfx는 좀 더 테스트해보고」. 그 밖에: 코드로 만든 효과음 3의 칸 연결(`SoundConfig` · UI 클릭음 재생 자리 없음 Research 3-3). *(2026-12-09 닫힘 — 종전 「아이콘 3 · 효과음 3의 칸 연결(스킬 `_icon` 칸 — 설정 도구가 칸을 지우는 문제 Research 2-5 선행 …)」 중 아이콘 부분: 스킬 아이콘 15장 연결 · 설정 도구가 아이콘 칸을 건드리지 않게 고침 · 사용자 수용, [스킬 아이콘 Task Plan 16절](<_Tasks/2026-12-02/04_14_skill-icons-batch/Plan.md#16-result>))* *(2026-11-30 갱신 — 종전 「아이콘 Import 표준(가이드 Bilinear · ASTC vs 기존 Point) 사용자 확인」은 사용자가 Bilinear 표준으로 정해 닫힘)* *(2026-12-01 닫힘 — 종전 「Point 필터 UI 스프라이트 14개의 Bilinear 전환 여부 — 화면 비교 뒤 결정」: 비교 뒤 사용자 「표준만 잡아두고 원래있던건 놔두자」로 기존 14개 Point 유지. 결정 · 근거는 [UIAssetGuide](Assets/UIAssetGuide.md) 「Unity Sprite Import 설정」)*. 근거: [코드 생성 에셋 시험 Plan 13절](<_Tasks/2026-11-29/10_47_procedural-asset-trial/Plan.md#13-result>) · CommonAssetGuide 「제작 경로」 |
| 🟢 낮음 · 추후 (2026-12-09 등록 — 사용자 의향) | **스킬 아이콘 후속.** (1) **사용하며 조정** — 원문 「사용해보면서 조정필요하면 조절해보자 우선 이대로 써볼게」. 면적 균형 ±20% 밖 4장(포격 지원 · 공습 · 신목의 각성 · 물결의 가호)은 수용 상태이며 조정 때 참고. (2) **스킬 쿨타임 정보 표시를 늘릴 때** 보이지 않는 비용 칸(`CostContainer`)을 그 자리로 재활용하려면 위치를 다시 정해야 한다 — 아이콘이 버튼의 80%를 덮어 겹친다(원문 「나중에 쿨타임에 대한 정보를 표기해줘야할수도있어」). *(2026-12-09 닫힘 — 종전 (3) 「주석 처리로 남긴 3줄의 최종 삭제 — 사용자 결정 대기」: 사용자 「구식코드는 삭제하고」로 최종 삭제(game-programmer — 설정 도구 2줄 · 스킬 패널 1줄, 동작 불변 · 컴파일 확인). 종전 (4) 「스킬 규칙 7 「아이콘」 행 문구 보완 여부 — 사용자 선택 대기」: B안 반영 — 2026-12-10 슬롯 이름 글자 기능 제거로 「아이콘만 표시」로 다시 개정)* 배지 사전 · 생성 방법은 [UIAssetGuide](Assets/UIAssetGuide.md#skill-icon-badge), 근거 [Task Plan 16-4](<_Tasks/2026-12-02/04_14_skill-icons-batch/Plan.md#16-result>) |
| 🟢 낮음 · 추후 (2026-12-02 등록 — 사용자 의향) | **앱 아이콘 디자인 개선.** Android 적응형 앱 아이콘은 흰 바탕 문제를 해결해 실기기 PASS로 닫혔고, 사용자가 디자인은 나중에 다시 다듬기로 했다 — 원문 「의도대로 잘됐어 나중에 예쁘게 잘만들어보자」. 지금 구성 · 칸 대응 · 생성 스크립트는 [UIAssetGuide](Assets/UIAssetGuide.md#app-icon-android) 「앱 아이콘 (Android)」. 착수 시기 · 방향(배경 · 전경 그림 · 제작 경로)은 미정. 근거: [적응형 앱 아이콘 Task Plan 14절](<_Tasks/2026-11-30/09_34_android-adaptive-app-icon/Plan.md#14-result>) |
| 별도 후속 | MistShrine 물안개 지속 VFX(시전 · 루프) — 지금 물안개는 동작하되 화면에 보이지 않는다 *(2026-12-10 갱신 — 종전 「… 지속 VFX(시전 · 루프) · 사용 아이콘 제작」, 사용 아이콘은 제작 · 연결 · 사용자 테스트 PASS로 닫음([물안개 아이콘 Task 결과](<_Tasks/2026-12-10/08_49_mist-shrine-icon/Plan.md#16-result>)))*(Buildings 「MistShrine 물안개 힐 시스템」 규칙 26, 목록은 [VFXSFXList](Assets/VFXSFXList.md) 「건물 특수 효과 이펙트」). 수치 확정은 밸런싱 별건 *(2026-11-25 — 종전 「높음·다음 작업: 물안개 1회 회복 횟수 10회 고정(11회 회복 경계 버그 수정)」 행은 수정 · 사용자 테스트 PASS로 닫음([회복 횟수 Task 결과](<_Tasks/2026-11-25/01_19_mistshrine-heal-tick-cap/Plan.md#12-final-result>)). 이 VFX/아이콘 항목은 그 행(그 전에는 「중간 · MistShrine 멀티」 행) 끝의 「물안개 지속VFX/사용 아이콘 제작은 별도」 메모를 독립 행으로 옮긴 것이다)* |
| 중간·기획 미확정 | 스킬 건물 실제 스킬 목록·값/슬롯·쿨다운·회복 지점 지정 등 데이터 결정. 로드아웃에 들어간 확정 스킬 15개의 수치는 임시값이며 밸런싱 확정이 아님 *(2026-11-03 갱신 — 로드아웃이 지원 스킬 기획의 15개로 교체됨([포격 Task Plan 10절](<_Tasks/2026-11-03/05_24_support-skill-foundation-bombardment/Plan.md#10-implementation-and-user-test>)). 직전 「현재 플레이스홀더를 완성 스킬 기획으로 승격하지 않음」)* |
| 보류 (2026-11-26 등록) | 정령 지원 스킬 **원소 공명** — 기능 기획 보류. 정령 5번 칸을 물결의 가호에 내주고 로드아웃에서 빠졌다(사용자 「원소 공명은 다음에 추가로 스킬 넣을때 하도록하고」 — **다음 스킬 추가 때** 다룬다). 다시 넣으려면 [스킬 규칙](GameSystemRules/GameSystemRules_Skills.md) 「공통 규칙」 규칙 4 「건물당 스킬 수 최대 5개」 때문에 **규칙 4 개정** 또는 **다른 정령 스킬과 교체** 중 하나를 사용자가 정한다(6번 칸은 철거 고정 — 규칙 9). 자산 `Skill_Spirit_ElementalResonance.asset`은 남아 있고 셋업 도구(유지)로 다시 넣는다. [물결의 가호 Task Plan 11-4](<_Tasks/2026-11-25/18_35_support-skill-tide-blessing/Plan.md#11-final-result>) |
| 결정 필요 | CanvasGroup 숨김 원칙의 제목/취소 버튼 예외를 규칙에 명시할지. 현재 알림 레이아웃의 SetActive 의도와 구현 수용을 뒤집는 작업은 아님 |
| 낮음·추후 기획 미결 | GDD의 Non-P2W 원칙과 카드 레벨업 스탯 증가·패배 후 광고 부활 원안의 충돌 검토. 선택·해결책은 아직 미정 |
| 낮음·보류 | 마법 타워·Idle/Patrol/Retreat 확장·서든데스·튜토리얼·카드/IAP 등 추가 콘텐츠 |
| 추후 추가 예정 | HP바. 현재 게임에는 없다. 추가되면 표시 시점은 [UnitCombatSynchronization](GameSystemRules/GameSystemRules_UnitCombatSynchronization.md) `NET-TIME-002`(「5. 서버 시간 재생」)의 같은 표현 시점 정책을 따른다. 우선순위·디자인 미정 *(2026-10-26 사용자 결정 「HP바는 나중에 추가할 생각」)* |
| 추후 조건부 | Victory/Defeat BGM 분리는 [Sound](GameSystemRules/GameSystemRules_Sound.md)의 LocalPlayerTeam.Set() 선행조건이 있는 향후 작업. 일반 게임종료 BGM·기존 사운드 구현을 미구현으로 되돌리지 않음 |
| 별도 백엔드 | 서버 전적 처리·Functions/IAP 등 실제 미완 범위. *(2026-12-07: 서버 전적 처리는 「네트워크·경기 흐름」 표의 인게임 이탈 2단계 행(UGS Cloud Code)으로 옮겨 관리)* Firebase 인증·이미 연결된 UGS Cloud Save/Leaderboards와 Firestore 새 계획을 섞지 않고 플랫폼/기능 선택은 확정 근거에 따라 진행 |
| 인프라 | Firebase/EDM SDK·플러그인의 버전 관리/신규 clone 재현성 방침. 과거 Auth 컴파일 게이트 제거 완료와 별개 |

## 로그·도구·코드 정리의 기존 잔여

| 우선 | 남은 확인/후보 |
|---|---|
| 중간·미관측 | 자연 엔진 오류가 발생한 회차의 전역 훅 수집. 오류0을 훅 미구현/완료의 증거로 해석하지 않음 |
| 중간·기존 조건 | NetworkCombatController 재경기 리셋의 서버 경로와 NetworkUpgradeController 지연 구독의 실제 스폰 레이스 관측. Client 정상/원래 분기 미실행과 구별 |
| 낮음·후보 | baseline measured_at 갱신의 과거 보고를 현행 도구와 대조해 처리 필요 여부 판정 |
| 낮음·후보 | ProductionTicker 종료 가드·재경기 RPC/일반 ServerRpc/NetworkUnit.SetAnimState의 스폰/종료 가드 검토. 기존 상위 가드·Inspector·동작 변경 필요를 구분 |
| 낮음·미확인 | 옛 LobbyUI.cs 사용 여부. 미참조 추측만으로 삭제하지 않음 |
| 낮음·범위 밖 후속 | FileSink/LogcatCapture의 Editor 로그 경로 문자열 중복 제거·접근 수준 조정. 로그 정책 변경이 아님 |
| 기존 미확인 | 무작위 맵2단계 실기 당시 콘솔 오류/경고 정체 분류 |
| 관찰 중 (2026-11-26 등록) | 통합 수집 메뉴 `Hexiege/Logs/Collect Device Logs and Create ZIP`의 첫 업로드에서 에디터 일일 로그 `_editor/2026-11-26/RuntimeLog.txt`(세션 00:31:56 시작)가 빠졌다 — **원인 미확인**(메인 세션의 첫 안내 「자정 넘김 때문」은 틀린 것으로 확인됨). 같은 메뉴로 다시 수집하자 포함됐다. **재발하면 압축 창의 결과 메시지를 먼저 확인한다.** 도구 · 로그 규범 변경 아님 — [물결의 가호 Task Plan 11-5](<_Tasks/2026-11-25/18_35_support-skill-tide-blessing/Plan.md#11-final-result>) |

Log.md·Task·raw txt.meta 등 보관 규범은 [LogRules](LogRules.md) §1.10/§2를 따른다. 옛 meta 규정 공백은 현재 미결이 아니며 여기서 정책을 복제하지 않는다.

## 기존 규칙·구현 점검의 잔여

| 우선 | 기존 조사 축 | 현재 관리 경계 |
|---|---|---|
| 높음 | 분류1 규정 대비 코드 누락 / 분류2 구현 불일치 | 기존 조사 목록의 닫힌 M-2 등을 제외한 미판정 잔여 |
| 중간/높음 | 분류3 규정 밖 구현 / 분류4 문서 사실 불일치 | 문서·승인 결정·실제 근거 대조가 필요 |
| 중단 | 분류5 코드 주석 검수 | 사용자 중단 결정 유지. 기존 부분 처리·잔여 목록은 원문에 보존하며 재개하지 않음 |
| 결정 필요 | 분류6 문서 간 미확정 충돌 | 확정되지 않은 쪽을 임의 선택하지 않음 |
| 기존 후속 | 테스트 후 삭제 표식 정리 | 기존 명시 대상·검증/삭제 승인 경계를 따른다 |

목록·우선순위의 근거는 [기존 전수 점검 Research](_Tasks/2026-10-01/05_19_rules-implementation-audit/Research.md)와 그 Plan의 중단 범위다.

<!-- 기존 문서 참조의 호환 앵커 -->
<a id="-a-2-매치메이킹-404-수정--호스트-결정-lobby-createorjoin-전환-a방식--초기-정상지속-관찰-중-2026-07-17"></a>
<a id="2026-10-09-assault-bounded-clock-history-readiness-추가-기록"></a>
<a id="ai-시나리오-재논의-사용자-추가-결정-2026-10-13"></a>
<a id="b-0-전역-gameprotocolversionbuild-호환성-관리--높음-2026-07-19-등록"></a>
<a id="b-1-로비-ui-비주얼-폴리싱"></a>
<a id="b-2-재접속-실제-구현"></a>
<a id="c-0-싱글플레이-ai-시스템"></a>
<a id="c-1-게임-내-밸런싱"></a>
<a id="d-1-방어마법-타워"></a>
<a id="d-3-유닛-ai-상태머신"></a>
<a id="d-4-신규-유닛-프리팹-완성-16종"></a>
<a id="e-1-사운드bgm"></a>
<a id="e-2-튜토리얼"></a>
<a id="e-3-firebase-백엔드"></a>
<a id="e-4-로그인-시스템-구현-loginunity"></a>
<a id="f-3-피격-vfx-프리셋-연결--중간"></a>
<a id="f-4-미구현-특수-타격-클립-이벤트-주입--낮음"></a>
<a id="f-5-firebaseedm-저장소-방침-정리--중간-2026-07-13-등록"></a>
<a id="phase-a--네트워크-버그-수정"></a>
<a id="phase-b--네트워크-미완성-기능"></a>
<a id="phase-c--게임플레이-완성도"></a>
<a id="phase-d--콘텐츠-확장-백로그"></a>
<a id="phase-e--플랫폼폴리싱"></a>
<a id="phase-f--전투-타격-타이밍-동기화-후속-2026-07-12-등록"></a>
<a id="공통-이동-복귀-focused-종결-2026-10-15"></a>
<a id="밸런싱ai-시나리오-통합-재검토--추후-별도-작업"></a>
<a id="우선순위-요약"></a>
<a id="원래-교정-반영-감사-종결-2026-10-15"></a>
<a id="현행-진행-경계-2026-10-13-문서-정리"></a>
