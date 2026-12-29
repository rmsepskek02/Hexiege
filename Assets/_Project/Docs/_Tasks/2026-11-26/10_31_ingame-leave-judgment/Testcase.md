# 인게임 연결 끊김 판정 — Testcase (2차 실기)

## 무엇을 왜 확인하나요

경기 도중 한쪽 기기의 연결이 끊겼을 때(앱 강제 종료, 앱 내림, 와이파이·데이터 끔) 게임이 **누가 Host든 Client든 같은 규칙으로** 처리되는지 실제 기기로 확인합니다. 1차 실기에서는 실기기가 Host인 경우만 해 봤고 대부분 계획대로 동작했습니다([Research 9절](Research.md#9-1차-실기-결과-2026-11-26) — 참고용). 그 뒤 2차 수정으로 세 가지가 바뀌었기 때문에 다시 확인합니다.

- **문제가 생긴 쪽만 막습니다.** 연결이 끊긴 쪽(또는 Host가 사라져 게임이 멈춘 Client)은 반투명 덮개로 조작을 막고, 피해를 본 Host는 화면 위쪽에 「상대 연결 지연」 띠만 보여 주며 **조작을 막지 않습니다.**
- **덮개를 더 빨리 띄우고, 신호가 돌아오면 바로 걷습니다.**
- **끊긴 동안 인터넷을 여러 번 확인해** 한 번이라도 실패하면 「내가 끊긴 것」으로 판정합니다(1차에서 양쪽이 모두 「승리」를 본 일을 막기 위함).

> **[2026-12-07 3차] 다시 바뀐 점 — 1회차 S5 실기 결과를 보고 고쳤습니다** ([Plan 13절](Plan.md#13-3차-수정-2026-12-07)):
>
> - **Host가 자기 인터넷 확인 결과를 기다리는 동안에는 아무것도 띄우지 않습니다.** 종전에는 Host가 자기 와이파이를 껐는데도 「상대 연결 지연」 띠가 0.05초 깜빡였습니다(끊긴 것은 자기인데 상대 탓으로 안내한 틀린 표시). 이제 확인이 **실패하면 곧바로 오버레이**, **성공하면 띠**, 2초 넘게 결과가 없으면 오버레이입니다. 그래서 아래 1회차 S5~S8·S10의 기댓값 「띠가 먼저 뜨고 2초 안에 오버레이」는 **틀린 기댓값**이었고, 「띠 없이 곧바로 오버레이」로 고쳤습니다.
> - **끊긴 쪽이 끊겨 있는 동안 성이 무너지면, 누구 성이든 끊긴 쪽이 집니다.** Host가 유리할 때 자기 와이파이를 끄면 Host 쪽 게임은 계속 돌고(자동 전투) Client는 멈춰 대응할 수 없으므로, 그 사이 상대 성을 부숴 이기는 것을 막기 위함입니다. Client가 끊긴 동안 Host 성이 무너져도 Client가 집니다(같은 규칙). 새 TC **MULTI-1-C1, MULTI-2-C1, MULTI-2-C2** 로 확인합니다.
> - Host 게임을 멈추게 하는 방법은 이번에는 하지 않습니다(게임 시계 재설계가 필요해 별도 작업으로 보류).
> - 1회차 S1~S4는 이번 수정과 관계가 없어(띠가 뜨는 경우가 아님) **다시 하지 않아도 됩니다.** 이미 적은 결과는 그대로 둡니다.

> **[2026-12-07 마무리] 실기 대신 코드 검증으로 1단계를 닫았습니다** ([Plan 14절](Plan.md#14-qa-수정마무리-2026-12-07)):
>
> - 사용자 결정(2026-12-07) 원문: 「코드상으로 qa 시켜서 검증하고 넘어가」. 그래서 아래 TC 중 결과 칸이 비어 있는 것은 **실기로 하지 않았고**, 판정은 맨 아래 QA 절의 **코드 정적 분석** 판정입니다. 각 TC의 「판정」 줄이 그 근거 위치를 가리킵니다. 사용자가 적은 결과 칸은 고치지 않았습니다.
> - 정적 QA에서 나온 두 결함을 고쳤습니다(사용자 「추천대로 진행해」). ① 앱을 2~13초 내렸다 돌아온 기기는 그 정지를 「내 쪽 문제」로 기록해, 그 끊김이 판정까지 가면 내 이탈이 됩니다(양쪽 모두 「승리」가 나오던 경로를 막음). ② 「끊긴 쪽 패배」 성 파괴 규칙은 상대 신호가 **3.0초 이상** 끊긴 뒤부터 적용합니다(1초 남짓 흔들린 순간의 성 파괴가 승패를 뒤집지 않게). 그래서 **C1·C2 TC는 끊은 뒤 3초 이상 지나 성이 무너져야** 기댓값이 성립합니다.
> - 남은 한계(사용자 승인): 끊긴 지 1~3초 사이에 성이 무너져 경기가 끝나고 끊긴 쪽이 돌아오지 못하면 두 기기 결과가 엇갈릴 수 있습니다(양쪽 승리 또는 양쪽 패배). 2단계(서버 결과 확정)에서 다룹니다.
> - 3차 수정과 QA 수정은 이 마무리 때(2026-12-07) **Unity 컴파일·실기를 하지 않았습니다.** *(2026-12-26 갱신 — 그 뒤 폰 2대로 시험했습니다. 바로 아래)*

> **[2026-12-26] 폰 2대로 시험했습니다.** Note10(Android 12)과 S22(Android 16), main `4bd347a4` 개발 빌드이며 에디터는 쓰지 않았습니다. 아래 TC의 「실기기」는 끊긴 쪽 폰, 「에디터」는 상대 폰으로 읽습니다. **해 본 TC는 모두 기댓값대로였습니다.** 결과는 각 TC의 「결과 추가」 줄에 있고, 원래 결과 칸과 정적 판정은 그대로 두었습니다. 하지 못한 MULTI-1-S8(일부) · 1-S10 · 2-S1 · 2-F1과 화면 모습은 [남은 시험 문서](../../2026-12-26/21_35_two-phone-remaining-tests/Testcase.md)에서 이어 갑니다. *(2026-12-27 갱신 — 네 TC를 모두 했습니다. 각 TC의 「결과 추가」 줄에 있습니다. 2-F1은 양쪽 모두 패배로 나와 사용자 결정을 기다립니다.)*

아래 TC를 순서대로 진행하고, 각 TC의 「결과」 칸에 본 것을 적어 주세요. 진단 로그는 사용자가 보지 않아도 됩니다 — 테스트가 끝나면 로그 ZIP 하나만 올려 주시면 AI가 확인합니다.

용어:

- **오버레이** — 화면 전체를 덮는 반투명 막과 가운데 「네트워크 지연」(앱에서 막 돌아온 경우 「연결 복구 중」). 게임 조작이 막히고 **설정 버튼만** 눌린다.
- **띠** — 화면 위쪽의 「상대 연결 지연」 알림. **조작을 막지 않는다.**
- 시나리오 원본: [Plan 7-4](Plan.md#7-4-2차-테스트-시나리오-2026-11-26). 로그 판정 기준: [Plan 12절](Plan.md#12-2차-수정-2026-11-26)의 12-7 「구현 확정」 표.

---

## 준비

### 1. 빌드와 씬 준비 (한 번만)

1. PC에서 브랜치 `claude/ingame-disconnect-measure`를 받는다(3차 커밋 `61006c4`와 그 뒤 QA 수정(BUG-1·2) 커밋까지). *(2026-12-07 갱신 — 종전 「커밋 `de2a55c` 기준」. 2차 보완 시점의 값이었다)*
2. Unity를 열고 컴파일이 끝날 때까지 기다린다. 컴파일 오류가 나면 다음으로 넘어가지 말고 오류 내용을 알려 준다.
3. 메뉴 **`Hexiege/Setup/Network Lag Banner - Place In Game Scene`** 을 실행한다. **[2026-12-07: 완료 — 사용자가 실행해 띠 씬 배치를 커밋했다(`f8c7d0d`). 다시 실행하지 않아도 된다]**
   - 결과 창에 「NetworkLagBanner 생성 … 씬 저장 완료」가 뜨면 된다. 다시 실행해도 안전하다.
   - 1차 때 실행한 덮개(오버레이) 메뉴는 **다시 실행하지 않아도 된다.**
4. 씬 변경을 커밋·푸시한다. **[2026-12-07: 완료 — 위 3번과 같은 커밋]**
5. **Development 빌드**로 실기기에 설치한다(진단 로그가 개발 빌드에서만 남는다).

> **[2026-12-07 3차] 다시 빌드해야 합니다.** 3차 수정은 `61006c4`로 커밋됐고, 그 뒤 QA 수정(BUG-1·2)이 더해졌습니다. 두 수정 모두 **Unity 컴파일을 아직 돌리지 않았습니다.** 코드를 받은 뒤 Unity에서 **컴파일이 오류 없이 끝나는지 먼저 확인**하고(오류가 나면 멈추고 알려 준다), Development 빌드를 새로 만들어 실기기에 설치한다. 이번 빌드의 로그에는 `DiagRev=7`이 찍혀야 한다(종전 빌드 `16a5bd6a`는 3차 수정 전 빌드다). 띠 배치 메뉴(위 3번)는 다시 실행하지 않아도 된다. *(2026-12-07 마무리 갱신 — 종전 「3차 수정 코드는 아직 커밋되지 않았고」 · 「`DiagRev=6`이 찍혀야 한다」. QA 수정으로 `DiagRev`가 7이 됐다)*

### 2. 테스트 환경

- 에디터 Console의 **Error Pause를 끈다.**
- PC와 휴대폰 모두 **시간 자동 설정**을 켠다(두 기기 로그의 시각을 맞춰 보기 위함).
- 테스트 중에는 **PC에서 다른 창을 누르지 않는다**(에디터가 멈추면 결과가 흐려진다).

### 3. 진행 방식

- **커스텀 방**으로 한다. 시나리오마다 **새 경기**에서 시작한다.
- **1회차:** 실기기가 「방 만들기」(Host), 에디터가 참가(Client).
- **2회차:** 에디터가 「방 만들기」(Host), 실기기가 참가(Client).
- **끊는 쪽은 항상 실기기**다.
- 경기가 시작되고 **30초 뒤**에 조작한다(시작 직후는 감시가 아직 자리 잡지 않았을 수 있다).
- 조작한 뒤에는 결과가 나올 때까지, 적어도 **1분 이상** 양쪽 화면을 지켜본다.
- 「와이파이·데이터 끔」은 **와이파이와 모바일 데이터를 둘 다** 끄는 것이다. 데이터를 켜 둔 채면 실기기가 인터넷 확인에 성공해 결과가 달라질 수 있다.

---

## TC 목록

### 1회차 — 실기기 Host, 에디터 Client

> 실기기(Host)가 끊기면 에디터(Client) 쪽 게임 자체가 멈추므로, 에디터에는 **오버레이**가 뜨는 것이 정상이다.

### MULTI-1-S1: 실기기 강제 종료

> **[2026-12-07 3차]** 3차 수정과 무관(띠 비대상) — 재실행 불필요. 아래 결과 칸은 그대로 둔다.

**전제:** 1회차 구성. 새 경기 시작 후 30초가 지났다.

**동작:**
1. 실기기에서 최근 앱 목록을 열고 게임을 밀어 강제 종료한다.
2. 에디터 화면을 1분 이상 지켜본다.

**기댓값:**
- 실기기: 앱이 꺼진다.
- 에디터: 약 1초 뒤 「네트워크 지연」 오버레이 → 약 15초 뒤 「승리」 결과 화면과 「상대방이 떠났습니다」 → 30초 뒤(또는 로비 버튼으로) 로비. 혼자서 게임이 계속 진행되는 일이 없다.

**결과:** 실기기 동작 후 에디터 화면 바로 네트워크 지연 발생 게임 정지 상태로 기댓값과 동일한 결과

**결과 추가 (2026-12-26, 폰 2대, main `4bd347a4` 개발 빌드 — 메인 세션 판정):** PASS — 방장(Note10)을 강제 종료하자 참가자(S22)가 승리했다. 앞선 폰 2대 시험의 3번 경기다([Plan 8-4](../../2026-12-26/13_31_won-match-record-loss/Plan.md#8-4-폰-2대-시험-최종-코드)).

**판정 (2026-12-07 마무리 — 코드 정적 QA):** PASS — 사용자 실기(2차 빌드) 결과 칸 + 정적 확인. 3차·QA 수정과 무관. 근거 [QA 절 「TC별 판정」](#tc별-판정) · [재QA 「3. 회귀」](#3-회귀--기존-tc-판정13차--끊긴-쪽-패배-일관성-표)

### MULTI-1-S2: 실기기 5초 백그라운드

> **[2026-12-07 3차]** 3차 수정과 무관(띠 비대상) — 재실행 불필요. 아래 결과 칸은 그대로 둔다.

**전제:** 1회차 구성. 새 경기 시작 후 30초가 지났다.

**동작:**
1. 실기기에서 홈 버튼으로 앱을 내리고 5초 기다린다.
2. 앱으로 돌아온다.

**기댓값:**
- 실기기: 돌아왔을 때 「연결 복구 중」이 잠깐 보였다가 경기가 이어진다.
- 에디터: 오버레이가 뜨고, 실기기가 돌아와 신호가 오면 **곧바로** 사라지고 경기가 이어진다. 그동안 에디터 쪽 경기는 멈춰 있다.

**결과:** 실기기 동작 후 에디터는 바로 네트워크 지연상태 실기기에서 돌아오면 바로 복구 실기기는 연결복구중이 잠시 보였다가 진행

**결과 추가 (2026-12-26, 폰 2대, main `4bd347a4` 개발 빌드 — 메인 세션 판정):** PASS — 경기가 이어졌다.

**판정 (2026-12-07 마무리 — 코드 정적 QA):** PASS — 사용자 실기(2차 빌드) 결과 칸 + 정적 확인. 근거 [QA 절 「TC별 판정」](#tc별-판정) · [재QA 「3. 회귀」](#3-회귀--기존-tc-판정13차--끊긴-쪽-패배-일관성-표)

### MULTI-1-S3: 실기기 10초 백그라운드

> **[2026-12-07 3차]** 3차 수정과 무관(띠 비대상) — 재실행 불필요. 아래 결과 칸은 그대로 둔다.

**전제:** 1회차 구성. 새 경기 시작 후 30초가 지났다.

**동작:**
1. 실기기에서 홈 버튼으로 앱을 내리고 10초 기다린다.
2. 앱으로 돌아온다.

**기댓값:**
- MULTI-1-S2와 같다(실기기 「연결 복구 중」 → 이어짐, 에디터 오버레이 → 즉시 사라짐, 그동안 경기 정지).

**결과:** 기댓값과 동일 

**결과 추가 (2026-12-26, 폰 2대, main `4bd347a4` 개발 빌드 — 메인 세션 판정):** PASS — 경기가 이어졌다.

**판정 (2026-12-07 마무리 — 코드 정적 QA):** PASS — 사용자 실기(2차 빌드) 결과 칸 + 정적 확인. 근거 [QA 절 「TC별 판정」](#tc별-판정) · [재QA 「3. 회귀」](#3-회귀--기존-tc-판정13차--끊긴-쪽-패배-일관성-표)

### MULTI-1-S4: 실기기 20초 백그라운드

> **[2026-12-07 3차]** 3차 수정과 무관(띠 비대상) — 재실행 불필요. 아래 결과 칸은 그대로 둔다.

**전제:** 1회차 구성. 새 경기 시작 후 30초가 지났다.

**동작:**
1. 실기기에서 홈 버튼으로 앱을 내리고 20초 기다린다.
2. 앱으로 돌아온다.

**기댓값:**
- 실기기: 돌아오자마자 「연결이 끊겼습니다」 결과 화면(승패 글자 없음) → 30초 뒤 또는 로비 버튼으로 로비.
- 에디터: 오버레이 → 약 15초 뒤 「승리」와 「상대방이 떠났습니다」 → 로비.

**결과:** 기댓값과 동일 

**2026-12-26 폰 2대 시험:** 정확히 20초로는 하지 않았다. 같은 처리(13초 이상)인 약 14초는 확인했다 — 방장 패배, 참가자 승리([Plan 8-4](../../2026-12-26/13_31_won-match-record-loss/Plan.md#8-4-폰-2대-시험-최종-코드) 2 · 5번 경기).

**판정 (2026-12-07 마무리 — 코드 정적 QA):** PASS — 사용자 실기(2차 빌드) 결과 칸 + 정적 확인. 근거 [QA 절 「TC별 판정」](#tc별-판정) · [재QA 「3. 회귀」](#3-회귀--기존-tc-판정13차--끊긴-쪽-패배-일관성-표)

### MULTI-1-S5: 와이파이·데이터 5초 끔

**전제:** 1회차 구성. 새 경기 시작 후 30초가 지났다.

**동작:**
1. 실기기에서 와이파이와 모바일 데이터를 모두 끈다.
2. 5초 뒤 둘 다 다시 켠다.

**기댓값:**
- 실기기: ~~처음에는 조작을 막지 않는 띠가 뜨고, **2초 안에** 오버레이로 바뀐다.~~ **[2026-12-07 3차 정정 — 종전 문구는 구현과 달랐음: 띠 없이 곧바로(보통 0.1초 안) 오버레이가 뜬다. 「상대 연결 지연」 띠가 잠깐이라도 보이면 FAIL]** 연결이 돌아오면 사라지고 경기가 이어진다. 게임 연결이 돌아오지 않으면 약 15초 뒤 「연결이 끊겼습니다」가 나와야 하며, **「승리」가 나오면 안 된다**(1차에서 양쪽이 모두 「승리」를 본 문제).
- 에디터: 오버레이 → 연결이 돌아오면 사라지고 이어진다. 돌아오지 않으면 약 15초 뒤 「승리」.

**결과:** 실기기는 네트워크 지연이 나오면서 조작이 불가능했고 와이파이 연결이 되면 바로 시작가능했다. 에디터도 동일하나, 실기기는 네트워크 지연이 나온 상황에서 게임이 진행되었고 에디터는 멈췄으며, 복구되면서 동기화됐다 띠배치관련 작업을 UI 진행했으나 현상은 바뀌지 않았음

**결과 추가 (2026-12-26, 폰 2대, main `4bd347a4` 개발 빌드 — 메인 세션 판정):** PASS — 경기가 이어졌다. 끊긴 방장에는 덮개가 떴다.

**판정 (2026-12-07 마무리 — 코드 정적 QA):** CONDITIONAL PASS — 위 결과 칸은 **3차 수정 전 2차 빌드**의 한 판(띠 0.05초 깜빡임 → 3차에서 수정). 3차·QA 수정 빌드는 실기 미실행, 정적 확인만. 근거 [QA 절 「TC별 판정」](#tc별-판정) · [재QA 「3. 회귀」](#3-회귀--기존-tc-판정13차--끊긴-쪽-패배-일관성-표)

### MULTI-1-S6: 와이파이·데이터 30초 끔

**전제:** 1회차 구성. 새 경기 시작 후 30초가 지났다.

**동작:**
1. 실기기에서 와이파이와 모바일 데이터를 모두 끈다.
2. 30초 동안 끈 채로 둔 뒤 다시 켠다.

**기댓값:**
- 실기기: ~~띠 → 2초 안에 오버레이~~ **[2026-12-07 3차 정정: 띠 없이 곧바로 오버레이 — S5와 같음]** → 15초 안팎에 「연결이 끊겼습니다」 → 로비. (인터넷이 꺼진 동안은 로비 화면이 제대로 동작하지 않을 수 있다 — 관찰만 한다.)
- 에디터: 오버레이 → 약 15초 뒤 「승리」와 「상대방이 떠났습니다」 → 로비.

**결과:** 

**결과 추가 (2026-12-26, 폰 2대, main `4bd347a4` 개발 빌드 — 메인 세션 판정):** PASS — 기댓값대로였다.

**판정 (2026-12-07 마무리 — 코드 정적 QA):** CONDITIONAL PASS — 실기 미실행, 정적 확인만. 근거 [QA 절 「TC별 판정」](#tc별-판정) · [재QA 「3. 회귀」](#3-회귀--기존-tc-판정13차--끊긴-쪽-패배-일관성-표)

### MULTI-1-S7: 끊긴 상태에서 포기

**전제:** 1회차 구성. 새 경기 시작 후 30초가 지났다.

**동작:**
1. 실기기에서 와이파이와 모바일 데이터를 모두 끈다.
2. 실기기에 오버레이가 뜨면 설정 버튼 → 포기 → 확인을 누른다.

**기댓값:**
- 실기기: 확인을 누르자마자 「연결이 끊겼습니다」 결과 화면 → 로비. 「포기 요청 중」 같은 상태로 멈춰 있지 않는다.
- 에디터: 오버레이 → 약 15초 뒤 「승리」.
- **[2026-12-07 3차 정정]** 와이파이를 끄면 실기기에는 **띠 없이 곧바로** 오버레이가 뜬다(S5와 같음). 띠가 잠깐이라도 보이면 결과 칸에 적는다.

**결과:**

**결과 추가 (2026-12-26, 폰 2대, main `4bd347a4` 개발 빌드 — 메인 세션 판정):** PASS — 기댓값대로였다.

**판정 (2026-12-07 마무리 — 코드 정적 QA):** CONDITIONAL PASS — 실기 미실행, 정적 확인만. 근거 [QA 절 「TC별 판정」](#tc별-판정) · [재QA 「3. 회귀」](#3-회귀--기존-tc-판정13차--끊긴-쪽-패배-일관성-표)

### MULTI-1-S8: 오버레이 상태에서 조작 시도

**전제:** 1회차 구성. 새 경기 시작 후 30초가 지났다. 지을 수 있는 골드가 있다.

**동작:**
1. 실기기에서 와이파이와 모바일 데이터를 모두 끈다.
2. 실기기에 오버레이가 뜬 상태에서 건물 짓기·유닛 생산 버튼 등을 여러 번 눌러 본다.
3. 끈 지 5초 안에 와이파이·데이터를 다시 켠다.

**기댓값:**
- 실기기: 오버레이가 터치를 막는다. 연결이 돌아온 뒤에도 그때 누른 조작은 **반영되지 않는다**(나중에 대신 처리되지도 않는다).
- 에디터: 실기기가 누른 조작이 화면에 나타나지 않는다.
- **[2026-12-07 3차 정정]** 와이파이를 끄면 실기기에는 **띠 없이 곧바로** 오버레이가 뜬다(S5와 같음). 끈 직후 아주 짧은 순간(보통 0.1초 안)은 아무 표시 없이 조작이 될 수 있다 — 이 순간에 누른 조작은 관찰만 하고 FAIL로 보지 않는다.

**결과:**

**2026-12-26 폰 2대 시험:** 일부만 했다. 덮개가 뜨고 성을 누른 터치가 먹지 않는 것까지 봤다. 건물 짓기는 시도하지 않아 판정하지 않는다. [남은 시험 R8](../../2026-12-26/21_35_two-phone-remaining-tests/Testcase.md)

**결과 추가 (2026-12-27, 폰 2대, 글자 · 알림을 고친 개발 빌드 — 메인 세션 판정):** PASS — S22 방장이 끊긴 동안의 터치 4번이 모두 막혔고, 5.9초 만에 연결이 돌아온 뒤에도 양쪽에 건물이 없었다.

**판정 (2026-12-07 마무리 — 코드 정적 QA):** CONDITIONAL PASS — 실기 미실행, 정적 확인만. 근거 [QA 절 「TC별 판정」](#tc별-판정) · [재QA 「3. 회귀」](#3-회귀--기존-tc-판정13차--끊긴-쪽-패배-일관성-표)

### MULTI-1-S10: 끊기기 직전 1초 안의 조작

**전제:** 1회차 구성. 새 경기 시작 후 30초가 지났다. 지을 수 있는 골드가 있다.

**동작:**
1. 실기기에서 건물 짓기나 유닛 생산을 한 번 누른다.
2. 누른 뒤 **1초 안에** 와이파이와 모바일 데이터를 모두 끈다.
3. 5초 뒤 다시 켠다.

**기댓값:**
- **정답을 정해 두지 않은 관찰 항목이다.** 그 조작이 늦게라도 처리되는지, 처리된다면 언제쯤 화면에 나타나는지 본다. 결과를 보고 동작을 정한다.
- 실기기·에디터 양쪽에서 그 조작이 반영됐는지, 반영됐다면 대략 몇 초 뒤였는지 적는다.
- **[2026-12-07 3차 정정]** 끈 뒤 실기기 화면은 **띠 없이 곧바로** 오버레이다(S5와 같음).

**결과:**

**2026-12-26 폰 2대 시험:** 이번에도 하지 않았다. [남은 시험 R9](../../2026-12-26/21_35_two-phone-remaining-tests/Testcase.md)

**결과 추가 (2026-12-27, 폰 2대, 글자 · 알림을 고친 개발 빌드 — 메인 세션 판정):** 관찰 — S22 방장이 짓고 0.25초 뒤 끊었다. 끊기기 전에 상대에게도 전달돼 양쪽에 1개씩, 중복 없음.

**판정 (2026-12-07 마무리 — 코드 정적 QA):** 관찰 항목(판정 제외) — 실기 미실행. 진단 로그 경로만 정적 확인. 근거 [QA 절 「TC별 판정」](#tc별-판정)

### MULTI-1-C1: 끊긴 Host가 그 사이 상대 성을 부수면 Host 패배 **[2026-12-07 3차 신규]**

**전제:** 1회차 구성(실기기 Host, 에디터 Client). 3차 빌드(`DiagRev=6`) **[2026-12-07 QA 수정: `DiagRev=7` 빌드]**. 실기기(Host) 병력을 에디터(Client) 성 바로 근처까지 보내 **성을 공격하기 시작한** 상태다(성 체력이 많이 깎여 있으면 더 좋다).

**동작:**
1. 실기기 병력이 에디터 성을 공격하는 중에, 실기기에서 와이파이와 모바일 데이터를 모두 끈다.
2. 끈 채로 둔다. 실기기 화면은 오버레이로 막히지만 게임은 계속 돌아 병력이 성을 계속 공격한다.
3. 양쪽 화면을 1분 이상 지켜본다.

**기댓값:**
- **끊긴 동안 에디터 성이 무너진 경우:**
  - 실기기(Host): 성이 무너지는 순간 「승리」가 **아니라** 승패 글자 없이 「연결이 끊겼습니다」 결과 화면 → 30초 뒤(또는 로비 버튼으로) 로비.
  - 에디터(Client): 화면은 멈춘 채 오버레이 → 약 15초 뒤 「승리」와 「상대방이 떠났습니다」 → 로비.
  - 실기기가 「승리」를 보면 **FAIL**(악용이 막히지 않음).
- **15초 안에 성이 무너지지 않은 경우:** 관찰 — S6과 같은 흐름(실기기 「연결이 끊겼습니다」, 에디터 「승리」)이 나오는지 적는다. 결과 칸에 「성 안 무너짐」이라고 함께 적는다.
- **[2026-12-07 QA 수정 — 시간 조건]** 「끊긴 쪽 패배」 성 파괴 규칙은 상대 신호가 **3.0초 이상** 끊긴 뒤부터 적용된다. 그래서 위 기댓값은 **끊은 뒤 3초 이상 지나 성이 무너진 경우**에만 성립한다. 끊은 뒤 3초 안에 성이 무너지면 평소처럼 정상 승패가 나오며, 이것은 FAIL이 아니라 알려진 한계(QA 절 BUG-3)다 — 결과 칸에 「끊은 뒤 3초 안에 무너짐」과 본 결과를 적는다. 성 체력이 넉넉한 상태(끊은 뒤 무너지기까지 3초 넘게 걸릴 때)에서 시작한다.

**결과:**

**결과 추가 (2026-12-26, 폰 2대, main `4bd347a4` 개발 빌드 — 메인 세션 판정):** PASS — 방장 `SelfFaultCastleVoided`, 참가자 `OpponentLeft`(승리).

**판정 (2026-12-07 마무리 — 코드 정적 QA):** CONDITIONAL PASS — 실기 미실행, 정적 확인만. QA 수정 뒤 조건: 끊은 뒤 3초 이상 지나 성이 무너져야 기댓값이 성립한다. 근거 [QA 절 「TC별 판정」](#tc별-판정) · [재QA 「3. 회귀」](#3-회귀--기존-tc-판정13차--끊긴-쪽-패배-일관성-표)

---

### 2회차 — 실기기 Client, 에디터 Host

> 에디터(Host)는 피해를 본 쪽이고 자기 인터넷은 정상이므로, 에디터에는 **조작을 막지 않는 띠**가 뜨고 에디터 경기는 계속 진행되는 것이 정상이다.
>
> **[2026-12-07 3차 정정]** 에디터(Host)의 띠는 **자기 인터넷 확인이 성공한 뒤**에 뜬다. 확인 결과가 나오기 전(보통 0.1초 안)에는 아무 표시도 없다. 아래 TC의 「띠」는 모두 이 뜻이다. 확인이 2초를 넘겨 늦으면 잠깐 오버레이가 보였다가 띠로 바뀔 수 있다 — 결과 칸에 적는다.

### MULTI-2-S1: 실기기 강제 종료

**전제:** 2회차 구성. 새 경기 시작 후 30초가 지났다.

**동작:**
1. 실기기에서 최근 앱 목록을 열고 게임을 밀어 강제 종료한다.
2. 에디터 화면을 1분 이상 지켜본다. 띠가 떠 있는 동안 에디터에서 화면을 움직이거나 버튼을 눌러 조작이 되는지도 본다.

**기댓값:**
- 실기기: 앱이 꺼진다.
- 에디터: 약 1초 뒤 띠 「상대 연결 지연」(조작 가능, 오버레이 없음) **[2026-12-07 3차 정정: 띠는 에디터 자기 인터넷 확인 결과(성공) 뒤에 뜬다 — 결과 전에는 표시 없음. 체감은 같은 약 1초]** → 약 15초 뒤 「승리」와 「상대방이 떠났습니다」 → 로비.

**결과:**

**2026-12-26 폰 2대 시험:** 이번에도 하지 않았다. [남은 시험 R3](../../2026-12-26/21_35_two-phone-remaining-tests/Testcase.md)

**결과 추가 (2026-12-27, 폰 2대, 글자 · 알림을 고친 개발 빌드 — 메인 세션 판정):** PASS — S22를 강제 종료하자 방장에 알림이 떴고(건물 창 조작 가능), 15.3초 뒤 `OpponentLeft`로 승리했다.

**판정 (2026-12-07 마무리 — 코드 정적 QA):** CONDITIONAL PASS — 실기 미실행, 정적 확인만. 근거 [QA 절 「TC별 판정」](#tc별-판정) · [재QA 「3. 회귀」](#3-회귀--기존-tc-판정13차--끊긴-쪽-패배-일관성-표)

### MULTI-2-S2: 실기기 5초 백그라운드

**전제:** 2회차 구성. 새 경기 시작 후 30초가 지났다.

**동작:**
1. 실기기에서 홈 버튼으로 앱을 내리고 5초 기다린다.
2. 앱으로 돌아온다.

**기댓값:**
- 실기기: 돌아왔을 때 「연결 복구 중」이 잠깐 보였다가 경기가 이어진다.
- 에디터: 띠가 뜨고 **[2026-12-07 3차 정정: 확인 결과(성공) 뒤에. 결과 전에는 표시 없음]**, 실기기가 돌아와 신호가 오면 곧바로 사라진다. 그동안 에디터 경기는 **멈추지 않고 계속 진행**된다.

**결과:**

**결과 추가 (2026-12-26, 폰 2대, main `4bd347a4` 개발 빌드 — 메인 세션 판정):** PASS — 경기가 이어졌다.

**판정 (2026-12-07 마무리 — 코드 정적 QA):** CONDITIONAL PASS — 실기 미실행, 정적 확인만. 근거 [QA 절 「TC별 판정」](#tc별-판정) · [재QA 「3. 회귀」](#3-회귀--기존-tc-판정13차--끊긴-쪽-패배-일관성-표)

### MULTI-2-S3: 실기기 10초 백그라운드

**전제:** 2회차 구성. 새 경기 시작 후 30초가 지났다.

**동작:**
1. 실기기에서 홈 버튼으로 앱을 내리고 10초 기다린다.
2. 앱으로 돌아온다.

**기댓값:**
- MULTI-2-S2와 같다(실기기 「연결 복구 중」 → 이어짐, 에디터 띠 → 즉시 사라짐, 에디터 경기 계속 진행).

**결과:**

**결과 추가 (2026-12-26, 폰 2대, main `4bd347a4` 개발 빌드 — 메인 세션 판정):** PASS — 경기가 이어졌다.

**판정 (2026-12-07 마무리 — 코드 정적 QA):** CONDITIONAL PASS — 실기 미실행, 정적 확인만. 근거 [QA 절 「TC별 판정」](#tc별-판정) · [재QA 「3. 회귀」](#3-회귀--기존-tc-판정13차--끊긴-쪽-패배-일관성-표)

### MULTI-2-S4: 실기기 20초 백그라운드

**전제:** 2회차 구성. 새 경기 시작 후 30초가 지났다.

**동작:**
1. 실기기에서 홈 버튼으로 앱을 내리고 20초 기다린다.
2. 앱으로 돌아온다.

**기댓값:**
- 실기기: 돌아오자마자 「연결이 끊겼습니다」(승패 글자 없음) → 로비.
- 에디터: 띠 → 약 15초 뒤 「승리」와 「상대방이 떠났습니다」 → 로비.

**결과:**

**2026-12-26 폰 2대 시험:** 정확히 20초로는 하지 않았다. 같은 처리(13초 이상)인 15.4초는 확인했다 — 참가자 `SelfPauseDefeat`, 방장 `OpponentLeft`(다른 앱이 앞으로 나온 우연한 경우).

**판정 (2026-12-07 마무리 — 코드 정적 QA):** CONDITIONAL PASS — 실기 미실행, 정적 확인만. 근거 [QA 절 「TC별 판정」](#tc별-판정) · [재QA 「3. 회귀」](#3-회귀--기존-tc-판정13차--끊긴-쪽-패배-일관성-표)

### MULTI-2-S5: 와이파이·데이터 5초 끔

**전제:** 2회차 구성. 새 경기 시작 후 30초가 지났다.

**동작:**
1. 실기기에서 와이파이와 모바일 데이터를 모두 끈다.
2. 5초 뒤 둘 다 다시 켠다.

**기댓값:**
- 실기기: 오버레이 → 연결이 돌아오면 사라지고 이어진다. 게임 연결이 돌아오지 않으면 「연결이 끊겼습니다」.
- 에디터: 띠 → 연결이 돌아오면 사라지고 이어진다(돌아오지 않으면 약 15초 뒤 「승리」).

**결과:**

**결과 추가 (2026-12-26, 폰 2대, main `4bd347a4` 개발 빌드 — 메인 세션 판정):** PASS — 경기가 이어졌다. 끊긴 참가자는 덮개, 방장은 띠였다.

**판정 (2026-12-07 마무리 — 코드 정적 QA):** CONDITIONAL PASS — 실기 미실행, 정적 확인만. 근거 [QA 절 「TC별 판정」](#tc별-판정) · [재QA 「3. 회귀」](#3-회귀--기존-tc-판정13차--끊긴-쪽-패배-일관성-표)

### MULTI-2-S6: 와이파이·데이터 30초 끔

**전제:** 2회차 구성. 새 경기 시작 후 30초가 지났다.

**동작:**
1. 실기기에서 와이파이와 모바일 데이터를 모두 끈다.
2. 30초 동안 끈 채로 둔 뒤 다시 켠다.

**기댓값:**
- 실기기: 오버레이 → 15초 안팎에 「연결이 끊겼습니다」 → 로비.
- 에디터: 띠 → 약 15초 뒤 「승리」 → 로비.

**결과:**

**결과 추가 (2026-12-26, 폰 2대, main `4bd347a4` 개발 빌드 — 메인 세션 판정):** PASS — 참가자(S22)의 와이파이를 35초 끊자 방장이 승리하고 참가자는 `SelfDisconnected`였다. 앞선 폰 2대 시험의 6번 경기다([Plan 8-4](../../2026-12-26/13_31_won-match-record-loss/Plan.md#8-4-폰-2대-시험-최종-코드)).

**판정 (2026-12-07 마무리 — 코드 정적 QA):** CONDITIONAL PASS — 실기 미실행, 정적 확인만. 근거 [QA 절 「TC별 판정」](#tc별-판정) · [재QA 「3. 회귀」](#3-회귀--기존-tc-판정13차--끊긴-쪽-패배-일관성-표)

### MULTI-2-S7: 끊긴 실기기에서 포기

**전제:** 2회차 구성. 새 경기 시작 후 30초가 지났다.

**동작:**
1. 실기기에서 와이파이와 모바일 데이터를 모두 끈다.
2. 실기기에 오버레이가 뜨면 설정 버튼 → 포기 → 확인을 누른다.

**기댓값:**
- 실기기: 확인을 누르자마자 「연결이 끊겼습니다」 → 로비.
- 에디터: 띠 → 약 15초 뒤 「승리」.

**결과:**

**결과 추가 (2026-12-26, 폰 2대, main `4bd347a4` 개발 빌드 — 메인 세션 판정):** PASS — 기댓값대로였다.

**판정 (2026-12-07 마무리 — 코드 정적 QA):** CONDITIONAL PASS — 실기 미실행, 정적 확인만. 근거 [QA 절 「TC별 판정」](#tc별-판정) · [재QA 「3. 회귀」](#3-회귀--기존-tc-판정13차--끊긴-쪽-패배-일관성-표)

### MULTI-2-S8: 오버레이 상태에서 실기기 조작 시도

**전제:** 2회차 구성. 새 경기 시작 후 30초가 지났다. 실기기 쪽에 지을 수 있는 골드가 있다.

**동작:**
1. 실기기에서 와이파이와 모바일 데이터를 모두 끈다.
2. 실기기에 오버레이가 뜬 상태에서 건물 짓기·유닛 생산 버튼 등을 여러 번 눌러 본다.
3. 끈 지 5초 안에 다시 켠다.

**기댓값:**
- 실기기: 오버레이가 터치를 막고, 연결이 돌아온 뒤에도 그 조작은 반영되지 않는다.
- 에디터: 띠만 보이고, 실기기가 누른 조작은 나타나지 않는다.

**결과:**

**결과 추가 (2026-12-26, 폰 2대, main `4bd347a4` 개발 빌드 — 메인 세션 판정):** PASS — 끊긴 동안 시도한 건물 짓기는 반영되지 않았다.

**판정 (2026-12-07 마무리 — 코드 정적 QA):** CONDITIONAL PASS — 실기 미실행, 정적 확인만. 근거 [QA 절 「TC별 판정」](#tc별-판정) · [재QA 「3. 회귀」](#3-회귀--기존-tc-판정13차--끊긴-쪽-패배-일관성-표)

### MULTI-2-S9: 띠가 떠 있는 동안 에디터(Host) 조작

**전제:** 2회차 구성. 새 경기 시작 후 30초가 지났다. 에디터 쪽에 지을 수 있는 골드가 있다.

**동작:**
1. 실기기에서 와이파이와 모바일 데이터를 모두 끄고, 끈 채로 둔다.
2. 에디터에 띠가 뜨면 에디터에서 건물 짓기와 유닛 생산을 한다.
3. 결과가 나올 때까지 지켜본다.

**기댓값:**
- 실기기: 오버레이.
- 에디터: 띠가 떠 있어도 조작이 **실제로 처리된다** — 건물이 지어지고 생산이 진행된다. 버튼이 눌리지 않거나 눌려도 아무 일이 없으면 FAIL이다.

**결과:**

**결과 추가 (2026-12-26, 폰 2대, main `4bd347a4` 개발 빌드 — 메인 세션 판정):** PASS — 띠가 떠 있어도 방장이 조작할 수 있었다.

**판정 (2026-12-07 마무리 — 코드 정적 QA):** CONDITIONAL PASS — 실기 미실행, 정적 확인만. 근거 [QA 절 「TC별 판정」](#tc별-판정) · [재QA 「3. 회귀」](#3-회귀--기존-tc-판정13차--끊긴-쪽-패배-일관성-표)

### MULTI-2-S10: 끊기기 직전 1초 안의 실기기 조작

**전제:** 2회차 구성. 새 경기 시작 후 30초가 지났다. 실기기 쪽에 지을 수 있는 골드가 있다.

**동작:**
1. 실기기에서 건물 짓기나 유닛 생산을 한 번 누른다.
2. 누른 뒤 **1초 안에** 와이파이와 모바일 데이터를 모두 끈다.
3. 5초 뒤 다시 켠다.

**기댓값:**
- **정답을 정해 두지 않은 관찰 항목이다.** 그 조작이 늦게라도 Host(에디터)에서 처리되는지, 처리된다면 언제쯤 나타나는지 본다.
- 실기기·에디터 양쪽에서 그 조작이 반영됐는지, 반영됐다면 대략 몇 초 뒤였는지 적는다.

**결과:**

**결과 추가 (2026-12-26, 폰 2대, main `4bd347a4` 개발 빌드 — 메인 세션 판정):** 관찰 — 건물 짓기가 방장에 한 번 적용됐고, 참가자에는 연결이 돌아온 뒤 나타났다.

**판정 (2026-12-07 마무리 — 코드 정적 QA):** 관찰 항목(판정 제외) — 실기 미실행. 진단 로그 경로만 정적 확인. 근거 [QA 절 「TC별 판정」](#tc별-판정)

### MULTI-2-F1: 띠 상태의 Host가 포기하면 일반 패배

**전제:** 2회차 구성. 새 경기 시작 후 30초가 지났다.

**동작:**
1. 실기기에서 와이파이와 모바일 데이터를 모두 끄고, 끈 채로 둔다.
2. 에디터에 띠 「상대 연결 지연」이 뜨면, **끈 지 15초가 되기 전에**(띠가 뜬 뒤 몇 초 안에) 에디터에서 설정 버튼 → 포기 → 확인을 누른다.
3. 양쪽 화면을 1분 이상 지켜본다.

**기댓값:**
- 에디터: 「연결이 끊겼습니다」가 **아니라** 일반 경기 종료와 같은 「패배」 결과 화면이 나온다. 에디터 인터넷은 정상이므로 포기는 평소처럼 처리된다.
- 실기기: **관찰** — 계획 문서에 이 경우 실기기 쪽 결과가 정해져 있지 않다. 어떤 화면이 언제 나왔는지 적는다.
- 주의: 끈 지 15초가 지나 판정이 시작된 뒤에 포기하면 띠 상태여도 「연결이 끊겼습니다」가 나올 수 있다(알려진 남은 사례). 그 경우에는 결과 칸에 「15초 넘긴 뒤 포기」라고 함께 적는다.

**결과:**

**2026-12-26 폰 2대 시험:** 이번에도 하지 않았다. [남은 시험 R10](../../2026-12-26/21_35_two-phone-remaining-tests/Testcase.md)

**결과 추가 (2026-12-27, 폰 2대, 글자 · 알림을 고친 개발 빌드 — 메인 세션 판정):** 관찰 — 방장(S22)은 기댓값대로 평소의 「패배」였다. 끊긴 참가자(Note10)도 15초 뒤 `SelfDisconnected` 패배라 **양쪽 모두 패배**다. 그대로 둘지는 사용자 결정 대기.

**판정 (2026-12-07 마무리 — 코드 정적 QA):** CONDITIONAL PASS — 실기 미실행, 정적 확인만. 근거 [QA 절 「TC별 판정」](#tc별-판정) · [재QA 「3. 회귀」](#3-회귀--기존-tc-판정13차--끊긴-쪽-패배-일관성-표)

### MULTI-2-C1: 끊긴 Client의 병력이 Host 성을 부수면 Client 패배 **[2026-12-07 3차 신규]**

**전제:** 2회차 구성(실기기 Client, 에디터 Host). 3차 빌드(`DiagRev=6`) **[2026-12-07 QA 수정: `DiagRev=7` 빌드]**. 실기기(Client) 병력이 에디터(Host) 성을 **공격하고 있는** 상태다(성 체력이 많이 깎여 있으면 더 좋다).

**동작:**
1. 실기기 병력이 에디터 성을 공격하는 중에, 실기기에서 와이파이와 모바일 데이터를 모두 끈다.
2. 끈 채로 둔다. 에디터(Host) 쪽 게임은 계속 돌아 실기기 병력이 에디터 성을 계속 공격한다. 에디터에서는 성을 지키는 조작을 하지 않는다.
3. 양쪽 화면을 1분 이상 지켜본다.

**기댓값:**
- **끊긴 동안 에디터 성이 무너진 경우:**
  - 에디터(Host): 성이 무너지는 순간 「패배」가 **아니라** 「승리」와 「상대방이 떠났습니다」 → 로비. (끊긴 쪽은 실기기이므로 실기기가 진다.)
  - 실기기(Client): 오버레이 → 15초 안팎에 「연결이 끊겼습니다」(승패 글자 없음) → 로비.
  - 에디터가 「패배」를 보면 **FAIL**.
- **15초 안에 성이 무너지지 않은 경우:** 관찰 — S6과 같은 흐름(실기기 「연결이 끊겼습니다」, 에디터 「승리」)인지 적고, 결과 칸에 「성 안 무너짐」이라고 함께 적는다.
- **[2026-12-07 QA 수정 — 시간 조건]** 「끊긴 쪽 패배」 성 파괴 규칙은 상대 신호가 **3.0초 이상** 끊긴 뒤부터 적용된다. 그래서 위 기댓값은 **끊은 뒤 3초 이상 지나 성이 무너진 경우**에만 성립한다. 끊은 뒤 3초 안에 성이 무너지면 평소처럼 정상 승패가 나오며, 이것은 FAIL이 아니라 알려진 한계(QA 절 BUG-3)다 — 결과 칸에 「끊은 뒤 3초 안에 무너짐」과 본 결과를 적는다. 성 체력이 넉넉한 상태(끊은 뒤 무너지기까지 3초 넘게 걸릴 때)에서 시작한다.

**결과:**

**결과 추가 (2026-12-26, 폰 2대, main `4bd347a4` 개발 빌드 — 메인 세션 판정):** PASS — 방장 `PeerFaultCastle`(승리), 참가자 `SelfDisconnected`.

**판정 (2026-12-07 마무리 — 코드 정적 QA):** CONDITIONAL PASS — 실기 미실행, 정적 확인만. QA 수정 뒤 조건: 끊은 뒤 3초 이상 지나 성이 무너져야 기댓값이 성립한다. 근거 [QA 절 「TC별 판정」](#tc별-판정) · [재QA 「3. 회귀」](#3-회귀--기존-tc-판정13차--끊긴-쪽-패배-일관성-표)

### MULTI-2-C2: 끊긴 Client의 성이 무너지면 Host 승리 **[2026-12-07 3차 신규]**

**전제:** 2회차 구성(실기기 Client, 에디터 Host). 3차 빌드(`DiagRev=6`) **[2026-12-07 QA 수정: `DiagRev=7` 빌드]**. 에디터(Host) 병력이 실기기(Client) 성을 **공격하고 있는** 상태다.

**동작:**
1. 에디터 병력이 실기기 성을 공격하는 중에, 실기기에서 와이파이와 모바일 데이터를 모두 끈다.
2. 끈 채로 둔다. 에디터에서는 공격을 계속한다(띠가 떠 있어도 조작이 된다).
3. 양쪽 화면을 1분 이상 지켜본다.

**기댓값:**
- **끊긴 동안 실기기 성이 무너진 경우:**
  - 에디터(Host): 「승리」와 「상대방이 떠났습니다」 → 로비.
  - 실기기(Client): 화면은 멈춘 채 오버레이(성이 무너지는 모습은 보이지 않을 수 있다) → 15초 안팎에 「연결이 끊겼습니다」 → 로비.
- **15초 안에 성이 무너지지 않은 경우:** 관찰 — 결과 칸에 「성 안 무너짐」과 본 흐름을 적는다.
- **[2026-12-07 QA 수정 — 시간 조건]** 「끊긴 쪽 패배」 성 파괴 규칙은 상대 신호가 **3.0초 이상** 끊긴 뒤부터 적용된다. 그래서 위 기댓값은 **끊은 뒤 3초 이상 지나 성이 무너진 경우**에만 성립한다. 끊은 뒤 3초 안에 성이 무너지면 평소처럼 정상 승패가 나오며, 이것은 FAIL이 아니라 알려진 한계(QA 절 BUG-3)다 — 결과 칸에 「끊은 뒤 3초 안에 무너짐」과 본 결과를 적는다. 성 체력이 넉넉한 상태(끊은 뒤 무너지기까지 3초 넘게 걸릴 때)에서 시작한다.

**결과:**

**결과 추가 (2026-12-26, 폰 2대, main `4bd347a4` 개발 빌드 — 메인 세션 판정):** PASS — 방장 `PeerFaultCastle`(승리), 참가자 `SelfDisconnected`.

**판정 (2026-12-07 마무리 — 코드 정적 QA):** CONDITIONAL PASS — 실기 미실행, 정적 확인만. QA 수정 뒤 조건: 끊은 뒤 3초 이상 지나 성이 무너져야 기댓값이 성립한다. 근거 [QA 절 「TC별 판정」](#tc별-판정) · [재QA 「3. 회귀」](#3-회귀--기존-tc-판정13차--끊긴-쪽-패배-일관성-표)

---

### 모든 시나리오 공통 — 눈으로 볼 것

### MULTI-V1: 오버레이·띠의 표시 시점과 모습

**전제:** 위 TC들을 진행하는 동안.

**동작:**
1. 끊길 때와 돌아올 때 오버레이·띠가 뜨고 사라지는 순간을 지켜본다.
2. 띠가 떠 있을 때 화면 조작이 되는지 본다.

**기댓값:**
- 오버레이·띠가 게임이 멈추는 순간, 다시 움직이는 순간과 **거의 동시에** 뜨고 사라진다(1차에서는 1~2초 늦었다).
- 띠가 떠 있을 때 조작이 막히지 않는다.
- 오버레이·띠가 짧게 **자주 깜빡이지** 않는다.
- 오버레이는 반투명이고 글자가 가운데이며, 오버레이 위에서는 설정 버튼만 눌린다.

**결과:**

**2026-12-26 폰 2대 시험:** 따로 판정하지 않았다. 띠가 왼쪽 위 인구 줄을 가리는 것이 보여, 띠를 작은 알림으로 줄이기로 했다(구현 전). [남은 시험 R7](../../2026-12-26/21_35_two-phone-remaining-tests/Testcase.md)

**결과 추가 (2026-12-27, 폰 2대, 글자 · 알림을 고친 개발 빌드 — 메인 세션 판정):** 작은 알림으로 바꾼 뒤 인구 줄이 보이고 조작도 된다(R7 PASS). 표시 시점과 깜빡임은 따로 판정하지 않았다.

**판정 (2026-12-07 마무리 — 코드 정적 QA):** CONDITIONAL PASS — 정렬 값·입력 통과 설정만 정적 확인. 깜빡임·모습은 눈으로 봐야 하는 항목이라 실기 전에는 판정 불가. 근거 [QA 절 「TC별 판정」](#tc별-판정)

---

## 결과 기록 방법

각 TC의 「결과:」 뒤에 아래처럼 적어 주세요. 문장이 서툴러도 괜찮고, 본 그대로 적는 것이 가장 좋습니다.

- **기댓값과 같으면:** `PASS`
- **기댓값과 다르면:** `FAIL — ` 뒤에 실제로 본 것. 예: `FAIL — 에디터에 띠가 아니라 오버레이가 떴고 조작이 막힘`
- **대체로 맞지만 애매하면:** `CONDITIONAL PASS — ` 뒤에 애매했던 점. 예: `CONDITIONAL PASS — 띠가 2~3번 깜빡였음`
- **관찰 항목(MULTI-1-S10, MULTI-2-S10, MULTI-2-F1의 실기기 쪽):** `관찰 — ` 뒤에 본 것과 대략의 시간. 예: `관찰 — 켠 뒤 약 2초 뒤 건물이 지어짐`
- **[2026-12-07 3차] MULTI-1-C1, MULTI-2-C1, MULTI-2-C2에서 성이 무너지지 않았으면:** `관찰 — 성 안 무너짐` 뒤에 본 흐름.
- **[2026-12-07 QA 수정] 같은 TC에서 끊은 뒤 3초 안에 성이 무너졌으면:** `관찰 — 끊은 뒤 3초 안에 무너짐` 뒤에 본 결과(정상 승패가 나오는 알려진 한계).
- **못 했으면:** `미실행 — ` 뒤에 이유.
- 같은 TC를 여러 번 했으면 회차마다 한 줄씩 적는다. 예: `1번째 PASS / 2번째 FAIL — 양쪽 모두 승리`
- 시간이 중요한 항목(「약 1초」, 「약 15초」)은 대략이면 된다. 정확한 시간은 로그로 AI가 확인한다.

---

## 로그 올리기

모든 TC를 마친 뒤(또는 중간에 이상한 일이 생겼을 때) 한 번에 올린다.

1. 에디터 메뉴 **`Hexiege/Logs/Collect Device Logs and Create ZIP`** 을 연다.
2. 세션을 고르고 **「선택 앱 로그+Logcat 수집·ZIP」** 을 누른다.
3. 작업명은 **`ingame-leave-judgment`** 로 입력한다(영문 소문자·숫자·하이픈만 허용된다).
4. 만들어진 ZIP **하나**를 올린다. 이 ZIP에 에디터 로그도 함께 들어가므로 에디터 로그를 따로 올릴 필요는 없다.

---

## QA 섹션

> qa-tester·메인 세션 전용. 이벤트 이름·키는 [Plan 12절](Plan.md#12-2차-수정-2026-11-26)의 12-6·12-7 「구현 확정」 표와 Plan 6절을 단일 소스로 한다. 아래는 TC별 핵심 값만 옮긴 것이며, 값이 다르면 Plan이 우선한다. **[2026-12-07 3차: 3차 값은 [Plan 13-6](Plan.md#13-6-진단-로그-diagrev6)이 단일 소스. 아래 표의 `Mode=Banner Reason=PendingProbe`는 모두 `Mode=None Reason=PendingProbe`로 읽는다]**

### 공통

- 검색어 `Diag=Disconnect`, 이번 회차만 `DiagRev=3` **[2026-12-07 3차: `DiagRev=6`]** **[2026-12-07 QA 수정: `DiagRev=7`]**. 접두어 `[DISC-DIAG]`.
- 경기마다 양쪽에 `LinkWatchStart` 1줄(`HeartbeatSec=0.5`, `DelaySilenceSec=1.0`, `JudgeSec=15.0`, `SelfPauseSec=13.0`, `ProbeIntervalSec=4.0`, `PendingProbeBannerMaxSec=2.000` 등) — 2차 값으로 도는지. **[2026-12-07 3차: + `SelfFaultCastleRule=Voided`, `PeerFaultCastleRule=PeerLoses`]** **[2026-12-07 QA 수정: + `FaultCastleRuleMinSilenceSec=3.0`, `SelfPauseRule=SelfCause`. 로그 표기 정정 — `PendingProbeBannerMaxSec`는 실제 로그에 소수 한 자리 `2.0`으로 찍힌다(종전 표기 `2.000`은 코드와 달랐다 — QA DOC-3)]**
- **[2026-12-07 QA 수정 — 같은 키 이름, 다른 뜻(QA DOC-5)]** `LinkWatchStart`의 `SelfPauseSec=13.0`은 **스스로 패배 기준값**이고, `LinkVerdict`의 `SelfPauseSec`는 **이번 끊김 구간에 기록된 앱 정지 시간**이다. 이벤트 이름과 함께 읽는다.
- **[2026-12-07 QA 수정]** `LinkVerdict Verdict=SelfLeft`인데 `AnyFailed=False`이면 `SelfPause=True`여야 한다(앱 정지 복귀 기록으로 내 이탈 — 재QA 5항).
- **[2026-12-07 3차]** Client 기기에서는 `SelfFaultEpisode`·`PeerFaultEpisode`·`CastleDestroyedDuring*` **0줄**이 정상(구간 판단은 Host 기기에서만).
- Host 스폰 시 `GraceDisabled Disabled=True`, `GraceStart` **0줄**(T-2).
- 기기당 `ResultShown` **1줄**(T-9). 경기 중 `UAS-SOLO` **0줄**(T-8). `DisconnectCallbackSub Count=1`, 끊김당 `ServerLostRaised` 최대 1줄(T-13). 로비 복귀 시 `LinkWatchStop`(T-12).
- 1차 미해결: S4 판 결과 화면 직후 `UAS-SOLO` 66줄(Research 9-4) 재발 여부를 다시 본다 — 전용 진단은 없음(Plan 12-10 한계 7).
- 두 기기 시각 비교는 `UtcMs`.

### TC별 확인 로그

| TC | 로그 이름 | 정상 판정 값 |
|---|---|---|
| MULTI-1-S1 | 에디터: `LinkDelayEnter`, `LinkBlockMode`, `LinkJudgeStart`, `LinkProbeResult`, `LinkVerdict`, `ResultShown` | `LinkDelayEnter SilenceSec` 1.0~1.5(T-3·T-21), `Mode=Overlay Reason=HostLost`(T-17), 판정 `SilenceSec` 15.0~16.0, `Verdict=OpponentLeft`, `ResultShown IsWin=True Cause=OpponentLeft Countdown=30` |
| MULTI-1-S2 / S3 | 실기기: `AppPause`, `LinkRecovering`, `LinkDelayExit`. 에디터: `LinkDelayEnter`, `LinkDelayExit` | 실기기 `PausedForSec<13`, `ExitBy=ResumeHold`(최소 표시 1.0 이상은 이 경우만 — T-4). 에디터 `ExitBy=Signal`, `SignalGapMs` 작음(T-21). 양쪽 `LinkVerdict`·`ResultShown` 0줄(T-14) |
| MULTI-1-S4 | 실기기: `SelfPauseDefeat`, `ResultShown`. 에디터: `LinkVerdict`, `ResultShown` | 실기기 `SelfPauseDefeat PausedForSec>=13`, `Cause=SelfPauseDefeat`. 에디터 `Verdict=OpponentLeft`, `IsWin=True` |
| MULTI-1-S5 | 실기기: `LinkBlockMode`, `LinkProbeStart`/`LinkProbeResult`, `LinkVerdict`. 에디터: `LinkBlockMode` | 실기기 `Mode=Banner Reason=PendingProbe` → `Mode=Overlay Reason=SelfProbeFailed`(확인 실패가 2초 전) 또는 `Reason=ProbeTimeout`(`EpisodeSec` 2.0~2.1, `ProbeCompleted=0`) → `SelfProbeFailed`(T-17 ⓐ). 확인 `Kind=Entry` → `Periodic` → `Judge`, `Seq` 증가, `AnyFailed=True`(T-16). 연결 미복구 시 실기기 `Verdict=SelfLeft` — **실기기 `IsWin=True`면 FAIL**(1차 양쪽 승리 재발). 에디터 `Reason=HostLost` **[2026-12-07 3차: 실기기 `Mode=None Reason=PendingProbe` → `Mode=Overlay Reason=SelfProbeFailed`(또는 2초 경과 시 `ProbeTimeout`). 실기기 `LagBannerShow` **0줄** — 1줄이라도 있으면 FAIL(종전 `ShownMs=52` 깜빡임 재발). 성 파괴 없이 복구 시 `SelfFaultEpisode Begin` → `End EndBy=Recovered`(경우 C)]** |
| MULTI-1-S6 | 실기기: `LinkBlockMode`, `LinkProbeResult`, `LinkVerdict`, `ResultShown`. 에디터: `LinkVerdict`, `ResultShown` | 실기기 S5와 같은 차단 전환, `AnyFailed=True` → `Verdict=SelfLeft`, `Cause=SelfDisconnected`. 에디터 `Verdict=OpponentLeft`, `IsWin=True` **[2026-12-07 3차: 차단 전환은 S5 3차 값과 같음, `LagBannerShow` 0줄. `SelfFaultEpisode End EndBy=Verdict`(경우 E)]** |
| MULTI-1-S7 | 실기기: `ForfeitRoute`, `OfflineForfeit`, `ResultShown` | `ForfeitRoute Route=Offline Why=Delay`(오버레이 상태) → `OfflineForfeit Reason=Delay` → `Cause=OfflineForfeit`. 「포기 요청 전송」만 남고 끝나는 경우 없음(T-11). 에디터 15초 판정 승리 **[2026-12-07 3차: 실기기 `LagBannerShow` 0줄]** |
| MULTI-1-S8 | 실기기(1회차 서버): `LagOverlayTap`, `CommandBlocked`, 그 조작의 `CommandApplied` | `LagOverlayTap TapCount>=1`, 그 조작의 요청 처리 줄 없음. `CommandBlocked` 0줄이어도 정상(T-10) **[2026-12-07 3차: 실기기 `LagBannerShow` 0줄. `Mode=None` 창(보통 0.1초 안) 동안의 조작은 막히지 않는 것이 정상 — 관찰]** |
| MULTI-1-S10 | 실기기: `CommandSent`, `CommandApplied` | 정답 미정 — `Seq`·`RecvSeq`·`DelayMs`·`Phase`·`Clock`을 기록해 사용자에게 보고(T-20) **[2026-12-07 3차: 실기기 `LagBannerShow` 0줄]** |
| MULTI-2-S1 | 에디터: `LinkBlockMode`, `LagBannerShow`/`LagBannerHide`, `LinkVerdict`, `ResultShown` | `Mode=Banner Reason=PendingProbe` → `Reason=PeerSide`, 에디터 Overlay **0줄**(T-17 ⓑ). `LagBannerShow BlocksInput=False`(T-18). 확인이 2초를 넘기면 `PendingProbe` → `ProbeTimeout` → `PeerSide`도 정상(T-17 ⓒ, 한계 8) — 이 경우 사용자 화면에 잠깐 오버레이가 보였을 수 있음. `Verdict=OpponentLeft`, `IsWin=True` **[2026-12-07 3차: 에디터 `Mode=None Reason=PendingProbe` → `Mode=Banner Reason=PeerSide`. `LagBannerShow`는 `PeerSide` 뒤에만. `PeerFaultEpisode Begin Reason=PeerSide`]** |
| MULTI-2-S2 / S3 | 실기기: `LinkRecovering`, `LinkDelayExit`. 에디터: `LagBannerShow`/`LagBannerHide`, `LinkDelayExit` | 실기기 `ExitBy=ResumeHold`. 에디터 띠 표시·숨김 짝, `ExitBy=Signal`. `LinkVerdict`·`ResultShown` 0줄 **[2026-12-07 3차: 에디터 띠는 `PeerSide` 뒤에만. `PeerFaultEpisode End EndBy=Recovered`(경우 D)]** |
| MULTI-2-S4 | 실기기: `SelfPauseDefeat`, `ResultShown`. 에디터: `LinkVerdict`, `ResultShown` | MULTI-1-S4와 같은 값, 에디터는 띠(`PeerSide`) 경유 |
| MULTI-2-S5 / S6 | 실기기: `LinkBlockMode`, `LinkProbeResult`, `LinkVerdict`. 에디터: `LinkBlockMode`, `LagBannerShow` | 실기기 `Mode=Overlay`(`HostLost` 또는 `SelfProbeFailed`). S6 실기기 `Verdict=SelfLeft`, 에디터 `Verdict=OpponentLeft`. 에디터 `Banner/PendingProbe` → `Banner/PeerSide` **[2026-12-07 3차: 에디터 `Mode=None Reason=PendingProbe` → `Banner/PeerSide`. S5 `PeerFaultEpisode End EndBy=Recovered`, S6 `EndBy=Verdict`(경우 D·E)]** |
| MULTI-2-S7 | 실기기: `ForfeitRoute`, `OfflineForfeit`, `ResultShown` | `Route=Offline Why=Delay` → `OfflineForfeit Reason=Delay` → `Cause=OfflineForfeit`. 에디터 15초 판정 승리 |
| MULTI-2-S8 | 실기기: `LagOverlayTap`. 에디터(Host): 실기기 조작의 `CommandApplied` | `LagOverlayTap TapCount>=1`, 에디터에 그 조작의 처리 줄 없음 |
| MULTI-2-S9 | 에디터: `CommandSent`, `CommandApplied`, `CommandBlocked`, `LagOverlayTap` | `Phase=Delayed\|Judging`, `Mode=Banner`인 `CommandSent` 다음에 같은 `Seq`의 `CommandApplied`(`Clock=Local`). `CommandBlocked`·`LagOverlayTap` **0줄**(T-19·T-10) |
| MULTI-2-S10 | 실기기: `CommandSent`. 에디터: `CommandApplied` | 정답 미정 — `Seq`·`RecvSeq`·`DelayMs`·`Phase` 대조(도착 순서는 가정 — 한계 2) |
| MULTI-2-F1 | 에디터: `ForfeitRoute`, `OfflineForfeit`, `ResultShown` | `ForfeitRoute Route=ServerRpc Why=Connected BlockMode=Banner`, `OfflineForfeit` **0줄** → 일반 패배 결과(T-11 보완). 판정 중(15초 이후) 포기면 `Why=Judging` → 「연결이 끊겼습니다」가 남은 사례(한계 5) — FAIL이 아니라 조건 미충족으로 분류. 실기기 쪽 결과는 Plan에 정의 없음 — 관찰값만 기록 |
| MULTI-1-C1 **[2026-12-07 3차]** | 실기기(Host): `SelfFaultEpisode`, `CastleDestroyedDuringSelfFault`, `ResultShown`, `DeferredShutdown`. 에디터(Client): `LinkVerdict`, `ResultShown` | Plan 13-6 경우 A — 실기기 `SelfFaultEpisode Begin Reason=SelfProbeFailed`(`EpisodeSec` 0.0~0.1) → `CastleDestroyedDuringSelfFault Verdict=SelfLeft` → `ResultShown IsWin=False Cause=SelfFaultCastleVoided Countdown=30` → `DeferredShutdown Found=True`. 에디터 `Verdict=OpponentLeft`, `ResultShown IsWin=True Cause=OpponentLeft`. 실기기 `IsWin=True`면 FAIL. 성 미파괴면 경우 E(`EndBy=Verdict`) **[2026-12-07 QA 수정(`DiagRev=7`): `SelfFaultEpisode Begin`은 무응답 3.0초에 열린다 — `SilenceSec>=3.0`, `MinSilenceSec=3.0`, `EpisodeSec`≈2.0(0.0~0.1 아님), `SelfPause=False`. 끊은 뒤 3초 안의 성 파괴는 구간 로그 없이 정상 결과(`Cause=Normal`)이며 FAIL이 아니다(BUG-3)]** |
| MULTI-2-C1 **[2026-12-07 3차]** | 에디터(Host): `PeerFaultEpisode`, `CastleDestroyedDuringPeerFault`, `ResultShown`. 실기기(Client): `LinkVerdict`, `ResultShown` | **[2026-12-07 QA 수정(`DiagRev=7`): `PeerFaultEpisode Begin`은 무응답 3.0초에 열린다 — `SilenceSec>=3.0`, `MinSilenceSec=3.0`, `EpisodeSec`≈2.0. 그 전의 성 파괴는 정상 결과(BUG-3)]** Plan 13-6 경우 B — 에디터 `PeerFaultEpisode Begin Reason=PeerSide` → `CastleDestroyedDuringPeerFault Verdict=OpponentLeft Cause=PeerFaultCastle` → `ResultShown IsWin=True Cause=PeerFaultCastle`. 실기기 `Verdict=SelfLeft`, `ResultShown IsWin=False Cause=SelfDisconnected`. 실기기 `SelfFaultEpisode`·`PeerFaultEpisode`·`CastleDestroyedDuring*` 0줄 |
| MULTI-2-C2 **[2026-12-07 3차]** | MULTI-2-C1과 같음 | Plan 13-6 경우 B — MULTI-2-C1과 같은 값. 무너진 성이 다르므로 `DestroyedSide` 값만 MULTI-2-C1과 달라야 한다(`Opponent\|Own` 중 어느 쪽이 기록되는지 대조) |
| MULTI-V1 | `LinkDelayEnter`, `LinkDelayExit`, `LinkDelaySummary` | 진입 `SilenceSec` 1.0~1.1, 해제 `ExitBy=Signal`(T-21). 깜빡임은 `ShortDelayCount`로 관찰(한계 6). 배치·겹침·반투명은 로그로 판정 불가(T-15) — 사용자 관찰값 사용 |

### 3차 정상 값 — 경우 A~G **[2026-12-07 3차, `DiagRev=6`]**

> **[2026-12-07 QA 수정 — `DiagRev=7`]** 아래 경우 A·B의 구간 시작(`SelfFaultEpisode` / `PeerFaultEpisode` `Begin`)은 상대 신호 무응답 **3.0초**에 열린다 — 정상 값 `SilenceSec>=3.0`, `MinSilenceSec=3.0`, `EpisodeSec`≈2.0(종전 표의 0.0~0.1은 수정 전 값). 예외: 앱 정지 복귀 기록이 있는 구간의 Host 자기 문제 구간은 3초를 기다리지 않고 열리며 `SelfPause=True`. 새 이벤트 `SelfFaultFromPause`(구간당 1줄, `PausedForSec` 2.0 이상 13.0 미만)는 재QA 5항 표를 따른다.

원본은 [Plan 13-6](Plan.md#13-6-진단-로그-diagrev6). 값이 다르면 Plan이 우선한다.

| 경우 | 해당 TC | Host 기기 | Client 기기 |
|---|---|---|---|
| A Host 와이파이 끔 + 성 파괴 | MULTI-1-C1 | `SelfFaultEpisode Begin Reason=SelfProbeFailed`(`EpisodeSec` 0.0~0.1) → `CastleDestroyedDuringSelfFault Verdict=SelfLeft` → `ResultShown IsWin=False Cause=SelfFaultCastleVoided Countdown=30` → `DeferredShutdown Found=True` | `LinkVerdict Verdict=OpponentLeft`, `ResultShown IsWin=True Cause=OpponentLeft` |
| B Client 와이파이 끔 + 성 파괴 | MULTI-2-C1, MULTI-2-C2 | `PeerFaultEpisode Begin Reason=PeerSide` → `CastleDestroyedDuringPeerFault Verdict=OpponentLeft Cause=PeerFaultCastle` → `ResultShown IsWin=True Cause=PeerFaultCastle` | `LinkVerdict Verdict=SelfLeft`, `ResultShown IsWin=False Cause=SelfDisconnected` |
| C Host 끔, 성 파괴 없이 복구 | MULTI-1-S5·S8·S10 | `SelfFaultEpisode End EndBy=Recovered` | — |
| D Client 끔, 복구 | MULTI-2-S5·S8·S10 | `PeerFaultEpisode End EndBy=Recovered` | — |
| E 성 파괴 없이 15초 | MULTI-1-S6, MULTI-2-S6 등 | 구간 `End EndBy=Verdict` | — |
| F Host 확인이 2초 넘은 뒤 성공 | (발생 시) | `SelfFaultEpisode Begin Reason=ProbeTimeout` → `End EndBy=PeerSideConfirmed` → `PeerFaultEpisode Begin` | — |
| G RTT만 느림 | (발생 시) | `Reason=Rtt`, 구간 로그 없음, 성 파괴는 정상 결과 | — |

- 공통: `LinkBlockMode Mode=None Reason=PendingProbe` 구간에는 `LagBannerShow` **0줄**. Client 기기에는 `SelfFaultEpisode`·`PeerFaultEpisode`·`CastleDestroyedDuring*` **0줄**.

### 판정 메모

- 판정은 WORKFLOW [5-1] 3단계(PASS / FAIL / CONDITIONAL PASS). S10·F1의 실기기 쪽은 정답 미정이므로 「관찰」로 기록하고 판정에서 제외한다. **[2026-12-07 3차: C1·C2 TC에서 성이 무너지지 않은 판은 「관찰」로 기록하고 판정에서 제외한다]**
- 띠 위치 계산(에디터 additive 씬)은 미확인 항목(한계 4) — 2회차 에디터 화면에서 띠 위치가 이상하면 별도 기록.

---

### 정적 분석 결과 (qa-tester) — 2026-12-07, 1~3차 구현 (커밋 b86b29e · faeab3a · 5d6de82 · de2a55c · 61006c4)

> **범위·방법:** 사용자 지시 「코드상으로 qa 시켜서 검증하고 넘어가」에 따라 **코드 정적 분석만** 했다(Unity·C# 컴파일러 없음 — 실행·컴파일 없음). 위 「결과」 칸(사용자 실기 기록)은 수정하지 않았다. 멀티플레이 TC는 모두 **에이전트 실기 불가 — 사용자 확인 필요**이며, 아래 판정은 「코드 경로가 기댓값대로 성립하는가」다.
> **판정 표기:** 사용자 실기 기록이 있는 TC(1회차 S1~S4)는 그 기록 + 정적 확인으로 PASS. 나머지는 코드 경로는 성립하나 실기 증거가 없으므로 **CONDITIONAL PASS**(실기 확인 필요). TC FAIL은 없다. 아래 BUG-1(Major)은 설계 결정이 필요한 조건부 결함이라 TC 판정은 바꾸지 않고 따로 기록한다(규칙 12 — 사용자 확인).
> **약어:** `Watch`=`Infrastructure/Network/InGameLinkWatch.cs`, `EndCtl`=`NetworkGameEndController.cs`, `Sched`=`Application/Services/InGameLinkProbeSchedule.cs`(`InGameLinkBlockPolicy.Decide`), `State`=`Application/NetworkLinkState.cs`.

#### TC별 판정

| TC | 판정 | 코드 근거 (역할별 추적) |
|---|---|---|
| MULTI-1-S1 | PASS (사용자 실기 + 정적) | Client(에디터): 무응답 1.0초 → `InGameLinkMonitor.Evaluate`가 Delayed(Silence) → `Decide`(Client, 확인 실패 없음)=Overlay/`HostLost`(Sched 329). 15초 또는 끊김 콜백 → `Judging` → `PumpProbes`(Watch 894) 판정 확인 성공 → `Conclude(OpponentLeft)` → `ConcludeMatchLocally`→`OnGameEnd`→`GameEndUI`(1226 `_opponentLeft`). 3차 변경은 이 경로(Client 쪽 `Decide` 갈래·`Conclude` 기본 인자 `deferShutdown=false`)를 바꾸지 않음 |
| MULTI-1-S2 / S3 | PASS (사용자 실기 + 정적) | 실기기(Host) 2~13초: `CheckFreeze`(Watch 784)→`OnResumedShort`→Delayed(Resume)=Overlay/`Recovering`. 에디터(Client): 신호 오면 `OnSignal`→`ExitDelay("Signal")`로 즉시 해제(InGameLinkMonitor). 3차 신규 구간 코드는 `Recovering`일 때 아무 일 없음(`UpdateFaultEpisodes`가 SelfProbeFailed·ProbeTimeout·PeerSide만 반응) |
| MULTI-1-S4 | PASS (사용자 실기 + 정적) | `pausedSec>=13` → `Conclude(SelfPauseDefeat)`(Watch 810). 에디터는 15초 판정 `OpponentLeft`. 3차 무관 |
| MULTI-1-S5 | CONDITIONAL PASS (3차 빌드 실기 재확인 필요) | Host(실기기): 무응답 1.0초 → `SyncAndPublish`가 구간 시작, 확인 결과 전 `Decide`=**None/PendingProbe**(Sched 367~380 — 3차 변경, `LagBannerShow` 불가: `ShowsLagBanner`는 Mode=Banner일 때만, State 277) → 첫 확인 실패 → Overlay/`SelfProbeFailed` + `UpdateFaultEpisodes`→`BeginSelfFaultEpisodeIfNeeded`(Watch 1138·1218). 복구 시 `SyncAndPublish`가 `EndSelfFaultEpisode("Recovered")`(Watch 1019). 미복구 15초 → `AnyFailed` → `SelfLeft`(PumpProbes 917). 에디터(Client): Overlay/`HostLost` |
| MULTI-1-S6 | CONDITIONAL PASS | 위와 같음 + 판정 `Conclude(SelfDisconnected)`이 `EndSelfFaultEpisode("Verdict")`로 구간을 닫음(Watch 1423), 연결 종료는 즉시(미룸 아님) |
| MULTI-1-S7 | CONDITIONAL PASS | `EndCtl.GetOfflineForfeitReason`(641): Phase=Delayed + Mode=Overlay → `"Delay"` → `ConcludeOfflineForfeit`→`ConcludeMatchLocally`(2052)로 서버 응답 대기 없이 종료. 3차 구간은 `OnMatchResultDecided`에서 `EndSelfFaultEpisode("MatchEnd")`로 닫힘 |
| MULTI-1-S8 | CONDITIONAL PASS | 12개 입구가 `TryBlockPlayerCommand`로 Overlay일 때만 차단(State 268) — 입구 12곳 전수 확인(아래). 월드 입력은 `GameBootstrapper.Setup.cs` 753 `isWorldInputBlocked`. 끈 직후 `None/PendingProbe` 창에서는 조작이 통과(문서 정정과 일치) |
| MULTI-1-S10 | 관찰 항목(판정 제외) — 진단 경로 PASS | 보낸 쪽 `NoteCommandSent`(차단 검사 뒤·RPC 직전) ↔ Host `NoteCommandApplied`(ServerRpc 맨 앞), Host 자신의 조작은 `Clock=Local` |
| MULTI-1-C1 (3차) | CONDITIONAL PASS | Host: Overlay/`SelfProbeFailed` → `SelfFaultEpisode Begin` → 성 파괴 시 `GameEndUseCase`(120)→`State.TryHandleCastleDestroyed`(324)→`Watch.OnCastleDestroyed`(1295)→`Conclude(selfLeft:true, SelfFaultCastleVoided, deferShutdown:true)`→`ConcludeMatchLocally`(`_announced=true`로 승자 발표 억제)→`OnGameEnd`→`GameEndUI`: `_selfDisconnected`, `isWin=false`, 카운트다운 30. 다음 `Update`의 `RunDeferredShutdown`(1385) → `DeferredShutdown`. Client: 15초 판정 `OpponentLeft`. **실기 시 성 파괴가 끊은 뒤 약 1.0초 + 첫 확인 시간 이후여야 함(DOC-1)** |
| MULTI-2-S1 | CONDITIONAL PASS | Host(에디터): 무응답 1.0초 → `None/PendingProbe` → 확인 성공 → Banner/`PeerSide`(Sched 382) → `BeginPeerFaultEpisodeIfNeeded`. Overlay 0줄(`anyFailed=false`, 확인 2초 이내 가정). 띠는 `blocksRaycasts=false`·레이캐스트 대상 없음(`NetworkLagBannerUI` ApplyVisible/MakePassThrough), 조작은 `BlocksPlayerCommands=false`로 통과. 15초(또는 콜백) → `OpponentLeft` |
| MULTI-2-S2 / S3 | CONDITIONAL PASS | Client 복귀 → Host `OnSignal`→`ExitDelay`→`SyncAndPublish`가 `EndPeerFaultEpisode("Recovered")`(1020). Host 경기 계속 진행(Host 쪽 정지 코드 없음) |
| MULTI-2-S4 | CONDITIONAL PASS | MULTI-1-S4와 같음(Client `SelfPauseDefeat`), Host는 Banner 경유 `OpponentLeft`. **단 Client가 13초 이상 뒤에 돌아왔을 때 Host가 이미 연결을 내린 뒤라도 Client `CheckFreeze`가 `SelfPauseDefeat`로 수렴** |
| MULTI-2-S5 | CONDITIONAL PASS | Client: Overlay(`SelfProbeFailed`/`HostLost`). Host: Banner/`PeerSide`, 복구 시 `EndPeerFaultEpisode("Recovered")`(경우 D) |
| MULTI-2-S6 | CONDITIONAL PASS | Client: `AnyFailed` → `SelfLeft`. Host: 15초 `OpponentLeft`, `EndPeerFaultEpisode("Verdict")`(경우 E) |
| MULTI-2-S7 | CONDITIONAL PASS | MULTI-1-S7과 같은 코드(역할 무관 `GetOfflineForfeitReason`) |
| MULTI-2-S8 | CONDITIONAL PASS | MULTI-1-S8과 같은 코드(Client가 서버 RPC를 보내기 전 차단) |
| MULTI-2-S9 | CONDITIONAL PASS | Host Banner에서 `TryBlockPlayerCommand`=false → `NoteCommandSent` → 서버 RPC 직접 실행 → `NoteCommandApplied`. 차단·`LagOverlayTap` 경로 없음 |
| MULTI-2-S10 | 관찰 항목(판정 제외) — 진단 경로 PASS | Client→Host 도장 RPC(`CommandStampServerRpc`)는 조작 RPC 직전에 전송. 순서 보장은 NGO 가정(미확인) — `RecvSeq`로 대조 |
| MULTI-2-F1 | CONDITIONAL PASS | Host Banner에서 포기: `GetOfflineForfeitReason`은 Overlay·Judging일 때만 `"Delay"/"Judging"` → Banner면 null → `ForfeitServerRpc` 일반 패배, `ForfeitRoute Route=ServerRpc Why=Connected BlockMode=Banner`. 15초 이후 포기는 `"Judging"`(한계 5 — 문서와 일치) |
| MULTI-2-C1 (3차) | CONDITIONAL PASS | Host: `PeerFaultEpisode Begin`(PeerSide) → Host 성 파괴 → `OnCastleDestroyed`: `!_selfFaultActive` → `_peerFaultActive && OnPeerFaultCastleDestroyed`(1353) → `Conclude(false, PeerFaultCastle, deferShutdown)` → `GameEndUI` 1227 `_opponentLeft`(승리 + 상대방이 떠났습니다), `DestroyedSide=Own`. Client: Overlay → 판정 `SelfLeft`(`AnyFailed`) |
| MULTI-2-C2 (3차) | CONDITIONAL PASS | 같은 코드, `DestroyedSide=Opponent`(Watch 1366: `destroyedTeam == myTeam ? Own : Opponent`) |
| MULTI-V1 | CONDITIONAL PASS (눈으로 보는 항목은 판정 불가) | 정렬 값 상수 210/211/212(`NetworkLagOverlayUI`)·205(`NetworkLagBannerUI`)와 `Game.unity`의 Canvas `m_SortingOrder` 210·205 일치, 덮개 `GraphicRaycaster` 있음, 띠 `blocksRaycasts=0`. 깜빡임·가독성·겹침은 실기 필요 |

#### 항목별 검증 결과

1. **끊긴 쪽 패배 일관성 표(Plan 13-4) — CONDITIONAL PASS.** 역할 대칭 코드: Host 자기 문제=`SelfFaultCastleVoided`(Host 패배), Client 쪽 문제=`PeerFaultCastle`(Client 패배=Host 승리), Client 기기에는 성 파괴 처리 코드가 없고(`GameEndUseCase`가 Client에서 먼저 return, `Watch.OnCastleDestroyed`가 `!_isServer`면 false) Client는 기존 15초 판정으로 수렴. 15초 미복구·13초 이상 백그라운드·강제 종료·연결 없는 포기 4행은 양쪽 코드 대칭. **다섯째 행(끊긴 동안 성 파괴)은 와이파이를 끈 채 유지하는 경우만 대칭이고, Client의 짧은 중단(앱 2~13초 백그라운드 등) 뒤 복귀하는 경우는 양쪽 승리가 가능하다(BUG-1).**
2. **판정 흐름 경계 — PASS(정적).**
   - 결론 중복 방지: `Watch._concluded` + `EndCtl._announced/_localConclusionDone` + `NetworkLinkState.IsMatchResultDecided` + `GameEndUseCase.IsGameOver`(OnGameEnd 구독으로 잠금) 4겹. 성 파괴/포기/판정 경쟁: 먼저 `OnGameEnd`를 낸 쪽이 이기고 나머지는 `LinkVerdictSkipped`·`ForfeitServerRpc`의 `_announced` 가드·`IsGameOver` return으로 막힘.
   - 미룬 연결 종료: 결론 시 `_shutdownPending=true`(`published && deferShutdown`일 때만), `Update`에서 「Ended면 return」보다 앞서 `RunDeferredShutdown`, `OnDestroy`에서도 보장. `ShutdownForLocalConclusion`은 옛 본문 그대로 이동(예외 삼킴).
   - 결과 화면·카운트다운·로비 복귀: `GameEndUI`가 `NetworkContext.IsNetworkActive || NetworkLinkState.IsMultiplayerMatch`로 멀티 판별(1208·810·1513), 결론 시 카운트다운 30초, `BackToLobby`는 `DetachDisconnectHandler`만 하고 연결이 이미 내려가 있어도 안전(`NotifyOpponentOfNormalLeave`·`ShutdownNetworkManager`가 `IsListening` 가드).
   - 혼자 진행 모드 차단: `NetworkCombatController.OnNetworkDespawn`이 `_matchEndObserved`가 false이고 `IsNetworkActive`면 `NetworkContextResetDeferral.Defer`(씬 언로드 때 Reset), 재스폰 시 `CancelForRespawn`. 성 파괴 결론 경로는 `OnGameEnd`가 먼저 나가므로 즉시 Reset(정상 경로와 동일).
   - 30초 유예 비활성화: `ReconnectionHandler.OnNetworkSpawn/Despawn`의 구독 4줄 주석 + `GraceDisabled` 로그. `ForceWin` 호출부는 `WaitAndForceWin` 하나뿐(구독이 꺼져 호출되지 않음).
   - 구독 누적 수정: `NetworkGameManager.AttachDisconnectHandler`(붙이기 전에 항상 먼저 뗌)·`DetachDisconnectHandler`로 8곳 교체, 남은 직접 구독 없음(grep). `InGameLinkWatch.StartWatching`은 `Unsubscribe()` 후 구독, `_gameEndSubscription` 재생성 전 Dispose.
3. **표시·입력 — PASS(정적).** `PendingProbe`=Mode None이라 띠·덮개 모두 없음(`ShowsLagOverlay`/`ShowsLagBanner` 둘 다 false). 띠: 205, `blocksRaycasts=false`, 그래픽 `raycastTarget=false`, `GraphicRaycaster` 비활성. 덮개: 210, `GraphicRaycaster` 있음, 설정 버튼 211·설정 창 212로 올림(씬 직렬화 참조 `_settingsButton/_settingsUI/_settingsPanelCanvas` 모두 `Game.unity`에 존재). 12개 조작 입구: `TryBlockPlayerCommand` 12곳(Building 3·Production 4·Upgrade 2·Mist 2·Skill 1)·`NoteCommandSent` 12곳·`NoteCommandApplied` 12곳 일치, 모두 「차단 검사 → 도장 → RPC」 순서이고 도장 번호는 차단되지 않은 조작에만 증가. 월드 입력은 `isWorldInputBlocked`로 `InputHandler`·`SkillAimController`·`CameraController` 3곳에 주입.
4. **컴파일 위험 정적 점검 — 확정된 오류 없음(미컴파일 변경분 61006c4 기준).**
   - 중괄호·괄호·대괄호 균형: 변경 파일 24개 전부 스크립트로 확인(주석·문자열 제외) — 불일치 0. `#if/#endif` 짝 일치(`NetworkCombatController` 42/42, `NetworkGameEndController` 3/3).
   - 시그니처↔호출부: `ConcludeMatchLocally(winner, cause, deferShutdown=false)`·`PublishLocalConclusion(..., deferShutdown=false)`·`Conclude(..., deferShutdown=false)`는 모두 기본 인자라 기존 호출(`EndCtl` 715, `Watch` 810·918)이 그대로 컴파일됨. `ShutdownForLocalConclusion`은 `internal static`이고 호출부는 같은 어셈블리. `Decide(..., episodeElapsedSec, out reason)` 호출부 1곳 일치. `SetCastleDestroyedHandler(HandleCastleDestroyed)`는 `Func<TeamId,bool>` 메서드 그룹 변환(정적 메서드).
   - enum·상수: `MatchEndCause.SelfFaultCastleVoided=5`·`PeerFaultCastle=6`, `InGameLinkBlockReason.PendingProbe/ProbeTimeout/PeerSide/HostLost/Recovering/Rtt/SelfProbeFailed` 모두 정의됨. 중복 멤버 이름 없음(`InGameLinkWatch` 109개 선언 확인).
   - 레이어: `Application`(`NetworkLinkState`·`GameEndUseCase`·모니터·일정)에 `Unity.Netcode`/`Infrastructure` 참조 없음, 정적 홀더 창구(`SetCastleDestroyedHandler`)로 의존성 역전. `Presentation→Infrastructure(DisconnectDiag)`는 기존 관행.
   - 릴리스 빌드: `DisconnectDiag`는 `#if` 밖(`[Conditional]`은 `ReportResultShown`만), `InGameDisconnectObserver` 호출은 `NetworkCombatController`의 `#if` 안 1곳뿐. `GameLog.Dev.*`가 `[Conditional]`이므로 로그 인자 안에 **논리에 필요한 부수효과가 있으면 릴리스에서 사라지는 위험**을 점검했으나(`_peerFaultCount++`·`queue.Dequeue()`·`ngm = FindFirstObjectByType`·`probeSchedule.Complete`) 모두 로그 호출 밖에 있음.
   - 미확인 API: `NetworkManager.OnTransportFailure`·`DisconnectReason`은 1차 측정 빌드(b86b29e, `InGameDisconnectObserver`)에서 이미 컴파일된 것과 같은 사용. `RpcDelivery`는 이번 변경분에 새로 쓰인 곳 없음(`NetworkCombatController` 2172는 6c97c6f 기존). NGO 패키지 소스는 이 환경에 없어 위 API의 시그니처를 직접 대조하지는 못했다.
   - 경고 수준(오류 아님): 주석 처리로 호출이 사라진 `ReconnectionHandler.OnClientDisconnected/OnClientReconnected/WaitAndForceWin` 미사용, `InGameLinkWatch._probeStartedAt` 대입만 있음, 릴리스에서 로그 전용 지역 변수(`DetachDisconnectHandler.wasAttached`) 미사용.
   - **한계:** 컴파일러가 없으므로 「오류 0」 보증이 아니라 「정적 점검에서 발견된 오류 0」이다. 3차 변경분의 실제 컴파일은 사용자가 Unity에서 확인해야 한다(Testcase 준비 3번).
5. **진단 로그(DiagRev=6) 대조 — PASS(정적).** 이벤트·키 이름이 Plan 13-6과 일치: `LinkBlockMode Mode=None Reason=PendingProbe`(이유 변경으로 1줄 남음), `SelfFaultEpisode/PeerFaultEpisode Op=Begin|End Reason|EpisodeSec|EndBy(Recovered·Verdict·CastleVerdict·PeerSideConfirmed·SelfFaultDetected·MatchEnd·StopWatching)`, `CastleDestroyedDuringSelfFault/PeerFault`(`DestroyedSide·Verdict·Cause`), `DeferredShutdown Cause·Found`, `ResultShown Cause·Countdown`(`GameEndUI` 1261), `LinkWatchStart`의 `SelfFaultCastleRule=Voided`·`PeerFaultCastleRule=PeerLoses`. 경우 A~G 흐름이 코드 순서와 맞음(성 파괴 로그 → 구간 `End EndBy=CastleVerdict` → `LinkVerdict` → `LocalConclusion` → `LinkWatchStop Reason=MatchEnd` → `ResultShown` → `DeferredShutdown`). Client 기기 0줄 조건도 코드로 성립(`UpdateFaultEpisodes`·`OnCastleDestroyed`가 `!_isServer`면 즉시 return). **불일치 1건: Plan 13-6·Testcase는 `PendingProbeBannerMaxSec=2.000`인데 코드는 `Sec()`(소수 1자리)라 `2.0`으로 찍힌다(DOC-3).**
6. **남은 한계(Plan 13-7) ↔ 코드 — 대체로 일치, 누락 3건.** 1~5번은 코드와 일치. 누락: (a) 실제로 「정상 승패」가 되는 창이 `PendingProbe`만이 아니라 **끊김 시점부터 무응답 1.0초(`DelayEnterSilenceSec`) + 첫 확인 결과까지**이다(DOC-1). (b) Client 짧은 중단 + 성 파괴 → 양쪽 승리(BUG-1). (c) 1초 이상 지터와 성 파괴의 우연 일치로 정상 승패가 뒤집힐 수 있음(BUG-2).

#### 발견 사항 (BUG-ID)

| ID | 심각도 | 내용 | 재현 경로·근거 | 비고 |
|---|---|---|---|---|
| BUG-1 | **Major** (설계 결정 필요 — 규칙 12) | Client가 2~13초 짧게 끊겼다 돌아오는 동안 성이 무너지면 **Host와 Client가 모두 「승리」**가 될 수 있다. Plan 13-4 다섯째 행(「누구 성이든 끊긴 쪽 패배 · Host/Client 같음」)과 어긋나고 13-7에 없다 | Client 앱을 5초 백그라운드 → Host가 1.0초 뒤 `PeerSide` → 성 파괴 → Host `OnPeerFaultCastleDestroyed`가 `PeerFaultCastle`(Host 승리)로 결론, `ConcludeMatchLocally`가 `_announced=true`로 승자 발표를 막고(EndCtl 350~368) 다음 `Update`에 연결 종료. Client가 돌아오면 `OnResumedShort`→연결 끊김 통보/`NetworkStopped`→`Judging`→판정 확인(인터넷 정상=성공)→`AnyFailed=false`→`OpponentLeft`(PumpProbes 915~921) → Client도 승리. 와이파이를 끈 경우는 Client의 첫 확인 실패가 구간 동안 유지돼(`AnyFailed` 래치) SelfLeft로 수렴하므로 해당 없음 | 정적 추론 — 「Host가 연결을 내리면 복귀한 Client가 끊김을 통보받는다」는 NGO 동작은 미확인(실기 필요). 수정 방향 후보(제안만): Host가 결론 뒤에도 연결을 유지해 승자 발표를 한 번 보낸다 / Client의 「최근 내 앱 정지」 이력이 있으면 `OpponentLeft`를 SelfLeft로 본다 / PeerFault 결론을 Recovering 구간 종료 뒤로 미룬다 — 각각 장단점이 있어 사용자 결정 필요 |
| BUG-2 | Minor (설계 위험) | Client 쪽 무응답이 1.0초만 넘으면(앱 지연·Relay 지터) Host 확인이 성공하는 즉시 「Client 쪽 문제 구간」이 열려, 그 안의 성 파괴가 **정상 승패를 뒤집는다**(특히 Host 성이 무너져 Client가 이겨야 하는 경우 Host 승리). 구간 진입에 최소 지속 시간·재확인이 없다 | `InGameLinkMonitor.DelayEnterSilenceSec=1.0`, `Decide`→PeerSide(completed≥1), `BeginPeerFaultEpisodeIfNeeded`. 하트비트 0.5초 간격이라 1초 지터는 모바일에서 드물지 않다 | 발생 확률은 낮다(마지막 타격과 겹쳐야 함). 사용자 확인 필요: 구간 진입을 더 길게(예: 2초)·확인 2회 성공 뒤로 할지 |
| DOC-1 | Minor (문서) | Plan 13-7 1번이 「PendingProbe 창(최대 2초, 보통 0.05초)」만 예외로 적는다. 실제 정상 승패 창은 **끊김 시점 + 무응답 1.0초 + 첫 확인 결과**(약 1.0~1.1초, 느린 인터넷이면 최대 약 3초)다 | `SyncAndPublish`의 `gap`은 Delayed(Silence)부터 | Testcase C1·C2 실기에서 끈 직후 약 1.1초 안에 성이 무너지면 「정상 승패」가 되므로 성 체력이 충분히 남은 상태(끈 뒤 2초 이상 걸릴 때)에서 시작할 것 |
| DOC-2 | Minor (문서) | Testcase 「준비」 1번(커밋 `de2a55c` 기준)과 3차 안내(「아직 커밋되지 않았고…」), Plan 13-5(「미커밋」)가 현재 사실(`61006c4` 커밋됨)과 다르다 | `git log` | 사용자 결과 칸이 아닌 안내문 — 문서 담당 갱신 대상 |
| DOC-3 | Suggestion | `PendingProbeBannerMaxSec=2.000` 표기(Plan 13-6·Testcase)와 실제 로그 `2.0` 불일치 | `Watch` 399~400 `Sec()`는 `F1` | 로그 판정 시 문자열 비교 주의 |

#### 실기 없이는 판정 불가한 항목 (사용자 확인 필요)

- 3차 빌드의 Unity **실제 컴파일 성공** 여부(준비 3번).
- 1회차 S5~S8·S10: 끈 직후 `None` 창 동안 띠가 정말 0줄인지(`LagBannerShow` 0줄), 확인 실패 시간.
- C1·C2 3개 TC의 성 파괴 판정·결과 화면·`DeferredShutdown Found=True`.
- BUG-1 재현(Client 짧은 중단 + 성 파괴)에서 Client가 실제로 연결 끊김 통보를 받는지, BUG-2의 지터 빈도.
- V1의 깜빡임·가독성·겹침, 설정 버튼·설정 창·포기 팝업 겹침 실제 화면, `UAS-SOLO` 0줄(혼자 진행 모드 재발 없음), `ResultShown` 기기당 1줄, 1차 미해결 `UAS-SOLO` 66줄 재발 여부(전용 진단 없음).
- 두 기기 입력 도장·처리 순서(`Seq`/`RecvSeq`)가 일치하는지(NGO 도착 순서 가정).

---

### 재QA (2026-12-07) — BUG-1 · BUG-2 수정분 정적 재검증 (qa-tester)

> **범위·방법:** 작업 트리(브랜치 `claude/ingame-disconnect-measure`, `61006c4` + 미커밋 수정)의 `git diff`와 변경 3개 파일 전체(`InGameLinkProbeSchedule.cs` · `InGameLinkWatch.cs` · `DisconnectDiag.cs`)를 읽고 호출 경로를 역할별로 추적했다. **코드 정적 분석만** 했다(Unity·C# 컴파일러 없음 — 실행·컴파일 없음). 위 TC 「결과」 칸(사용자 기록)은 수정하지 않았다. 코드는 수정하지 않았다.
> **약어:** `Watch`=`Infrastructure/Network/InGameLinkWatch.cs`, `Sched`=`Application/Services/InGameLinkProbeSchedule.cs`, `Mon`=`Application/Services/InGameLinkMonitor.cs`.

#### 종합 판정: CONDITIONAL PASS (정적)

BUG-1 · BUG-2 재현 경로는 코드상 닫혔다. 1~3차 TC 판정에 새로 FAIL 나는 항목은 없다. 다만 BUG-2 수정의 필연적 대가로 **새 창(BUG-3, Minor)** 이 생겼고, TC·Plan 문서의 기댓값 일부(EpisodeSec 등)가 수정 뒤 값과 어긋난다(DOC-4). 컴파일 위험은 정적 점검에서 발견되지 않았다(실제 컴파일은 사용자 Unity 확인 필요).

#### 1. BUG-1 (양쪽 승리) — 정적 CLOSED / 실기 확인 필요

| 확인 | 근거 | 판정 |
|---|---|---|
| 앱 복귀 시 기록이 구간 안에 적히는가 | `Watch.Update`(500~510)가 `CheckFreeze("FrameGap")`를 상태 틱보다 먼저 호출 → `OnResumedShort`(Mon 375)가 Phase=Delayed/Resume으로 바꾸고 `Apply`→`SyncAndPublish`가 구간을 먼저 연다(`BeginEpisode`) → 그 뒤 `MarkSelfPause`(Watch 856·871)가 `EpisodeActive`일 때만 기록. 순서 정상. `OnApplicationPause(false)`가 먼저 와도 `_lastAliveUtcMs` 하나로 재므로 한 번만 처리됨 | PASS |
| 이미 판정 중이었던 경우 | `OnResumedShort`는 Judging이면 None을 돌려주지만 Judging도 구간(`gap`)이라 `MarkSelfPause`가 그대로 기록(Watch 855 주석과 일치) | PASS |
| 결론에 반영되는가 | `PumpProbes`(Watch 995) `selfLeft = SelfCauseRecorded`(= `AnyFailed \|\| SelfPauseMarked`, Sched 188) → `SelfDisconnected`/SelfLeft. 재현 경로: Client 5초 정지 → Host `PeerFaultCastle`(성 파괴, 연결 종료) → Client 복귀(기록) → 연결 끊김 통보 → Judging → 판정 확인 성공이어도 SelfLeft = 패배. Host 승리와 일치(양쪽 승리 닫힘) | PASS |
| 13초 이상 | `pausedSec >= 13`은 기존 `SelfPauseDefeat` 그대로(Watch 826~834), `MarkSelfPause`에 닿지 않음 | 회귀 없음 |
| 기록이 경기를 오염시키지 않는가 | 신호 복귀 → `!gap` → `EndEpisode`, 다음 `BeginEpisode`가 `SelfPauseMarked/SelfPauseSec` 초기화(Sched 226). `SyncAndPublish`·`PumpProbes`의 `SelfCauseRecorded` 사용은 모두 `EpisodeActive` 안. 짧은 정지 뒤 정상 복구되면 경기 계속(S2/S3 기댓값 유지) | PASS |
| `AnyFailed` 의미 보존 | `AnyFailed`는 확인 실패 전용으로 남고(로그 키 의미 불변) 판정·차단만 `SelfCauseRecorded`를 씀. `AnyFailed` 외부 참조는 `Watch` 로그뿐(전수 grep) — 놓친 호출부 없음 | PASS |

**남은 구멍(BUG-1과 같은 종류, 수정 범위 밖):** 상대 첫 신호를 받기 전(`HasFirstSignal=false`)의 정지는 `LinkFreezeIgnored`로 무시돼 기록되지 않는다(씬 로딩 직후라 의도된 예외 — 기존 설계).

#### 2. BUG-2 (지터로 승패 뒤집힘) — 정적 CLOSED

- `UpdateFaultEpisodes`(Watch 1223~1257): 구간 **열기**만 `CanOpenFaultCastleEpisode`(Watch 1273)로 막고 **닫기**는 조건 없이 유지 — 이유가 바뀌었는데 옛 구간이 남는 일 없음. `SilenceSeconds`가 첫 신호 전 NaN이면 비교가 false라 열리지 않음(안전 쪽).
- 매 프레임 재평가: 지연 중은 `Apply`→`SyncAndPublish`, 판정 중은 `Update` 끝(Watch 약 560)의 추가 `SyncAndPublish`가 불러서 3.0초 도달 시점에 구간이 열린다.
- 로그 정상 값: Client 쪽 문제 구간 Begin은 `SilenceSec >= MinSilenceSec(3.0)`, `EpisodeSec`≈2.0(지연 진입 1.0초 + 2.0초). 1.0초 지터(무응답 1.0~3.0초 사이 회복)는 이제 구간이 열리지 않아 그 사이 성 파괴는 정상 승패.
- **예외 경로 실효성 확인:** `allowSelfPause=true`는 `UpdateFaultEpisodes`가 이유 `SelfProbeFailed/ProbeTimeout`일 때만 호출한다. 앱 정지 기록이 있는 구간에서 「연결 복구 중」(Recovering)이 도는 동안은 이유가 `Recovering`이라 구간이 열리지 않고(Host 앱이 멈춘 동안 게임도 멈추므로 문제 없음), **판정 중(Judging)이 되어 이유가 `SelfProbeFailed`로 바뀐 뒤에야** 3초 없이 열린다. 즉 「정지 기록이 있으면 Host 자기 문제 구간은 3초를 기다리지 않음」은 판정 중 진입 경우에만 실제로 작동한다. 결함은 아니고 보고서 설명의 범위 정정 사항.

#### 3. 회귀 — 기존 TC 판정(1~3차) · 끊긴 쪽 패배 일관성 표

| 항목 | 결과 |
|---|---|
| MULTI-1-S1~S4 (1회차 Client/Host 정지) | 변경 없음 — S2/S3은 `OnResumedShort`→Recovering→복구 시 구간 종료, 기록 삭제. S4(13초 이상)는 기존 경로. PASS 유지 |
| MULTI-1-S5~S8 · MULTI-2-S1~S9 · F1 | 차단 방식 `Decide` 입력만 `anyFailed`→`SelfCauseRecorded`로 바뀜. 정지 기록이 없으면 값이 같아 동작 불변. CONDITIONAL PASS 유지 |
| MULTI-1-C1 (Host 와이파이 끔 + 성 파괴) | **기댓값 조건 변경(DOC-4).** 구간이 무응답 3.0초부터 열려 `SelfFaultEpisode Begin`의 `EpisodeSec`가 0.0~0.1이 아니라 약 2.0, 첫 3초 안에 성이 무너지면 정상 승패(Host 「승리」)가 나온다 — TC 문구상 FAIL로 읽히므로 아래 BUG-3 참조. CONDITIONAL PASS 유지 |
| MULTI-2-C1 · C2 (Client 와이파이 끔 + 성 파괴) | 같은 이유로 `PeerFaultEpisode Begin`이 무응답 3.0초에 열림. 3초 뒤에 성이 무너지면 기댓값대로. CONDITIONAL PASS 유지 |
| 끊긴 쪽 패배 일관성 표(Plan 13-4) | 정지 2~13초 행: BUG-1 수정으로 「Client 정지 + Host 쪽 결론」 조합은 일관(Host 승리 ↔ Client 패배). 아래 BUG-3 · 한계 3건이 일관성이 깨지는 남은 조합 |

#### 4. 컴파일 위험 — 확정 오류 없음

- 중괄호·소괄호·대괄호 균형: 변경 3개 파일 모두 0(주석·문자열 제외, 스크립트 확인).
- 새 멤버: `Sched.SelfPauseMarked`(public get / private set) · `SelfPauseSec` · `SelfCauseRecorded`(expression-bodied) · `MarkSelfPause(double)`는 모두 `public`, `Watch`는 `_probeSchedule` 인스턴스로만 접근. `Watch.MarkSelfPause(double,string)`은 private이며 `Sched`의 같은 이름 메서드와는 서로 다른 클래스라 충돌 없음. `FaultCastleRuleMinSilenceSec`은 `private const double`. `CanOpenFaultCastleEpisode`·`MarkSelfPause` 호출부 인자 수·타입 일치. `Sec(double)`(Watch 1868) 존재, 삼항 연산자 괄호 정상.
- 기존 호출부: `InGameLinkBlockPolicy.Decide` 시그니처 불변(7인자+out 그대로), `AnyFailed`를 쓰는 외부 코드 없음(`.cs` 전수 grep: `Watch`·`Sched` 외 주석 1건뿐), `DiagRevision`을 읽는 코드는 `DisconnectDiag` 내부뿐. 새 using 필요 없음(`CultureInfo` 기존).
- 한계: 컴파일러가 없으므로 「정적 점검에서 발견된 오류 0」이다. 실제 컴파일은 사용자가 Unity에서 확인해야 한다.

#### 5. 새 진단 로그 키와 정상 값 (DiagRev=7)

| 로그 | 새 키 | 정상 값 |
|---|---|---|
| `LinkWatchStart` | `FaultCastleRuleMinSilenceSec` · `SelfPauseRule` | `3.0` · `SelfCause` |
| `SelfFaultFromPause` (신규, 구간당 1줄) | `PausedForSec` · `Source` · `EpisodeNo` · `Phase` · `Trigger` · `AnyFailed` · `IsServer` | `PausedForSec` 2.0 이상 13.0 미만, `Source=AppPause\|FrameGap`, 확인 성공이면 `AnyFailed=False` |
| `SelfFaultEpisode` / `PeerFaultEpisode` Begin | `MinSilenceSec`(+Self는 `SelfPause`) | `MinSilenceSec=3.0`, 일반 구간은 `SilenceSec>=3.0`·`EpisodeSec`≈2.0·`SelfPause=False`. 앱 정지 기록 구간만 `SelfPause=True`(이때 `SilenceSec`<3.0 가능) |
| `CastleDestroyedDuringSelfFault` / `…PeerFault` | `SelfPause` · `MinSilenceSec` | Peer: `SilenceSec>=3.0` |
| `LinkVerdict` | `SelfPause` · `SelfPauseSec` | `Verdict=SelfLeft`인데 `AnyFailed=False`이면 `SelfPause=True`여야 함. 정지 기록이 없으면 `False` · `0.0` |

- 주의(DOC-5, Suggestion): `LinkWatchStart`의 `SelfPauseSec=13.0`(스스로 패배 기준)과 `LinkVerdict`의 `SelfPauseSec`(기록된 정지 시간)은 **같은 키 이름에 뜻이 다르다.** 이벤트가 달라 충돌은 없지만 로그 판정 때 혼동 금지.
- 주의: `LinkVerdict`/`CastleDestroyedDuring*`/`SelfFaultEpisode Begin`의 `SelfPause`는 `EpisodeActive`일 때만 값을 읽는 곳과 읽지 않는 곳이 섞여 있다(`CastleDestroyedDuringPeerFault` 계열은 `SelfPauseMarked`를 가드 없이 읽음). 구간이 열려 있는 시점에만 불리므로 오값은 나지 않는다(로그 전용).

#### 6. 보고된 한계 ↔ 실제 코드 경로

| 보고된 한계 | 확인 |
|---|---|
| Host 2~13초 정지 중 Client도 실제로 끊기면 양쪽 패배 | 일치. Host 복귀 시 기록 → Judging → `SelfCauseRecorded`=SelfLeft(Host 패배), Client는 자기 확인 실패로 SelfLeft. **추가 확인:** Client가 의도적으로 나가 버린 경우(앱 종료)도 Host는 SelfLeft로 **진다**(Client가 이긴 것으로 처리되나 이미 없음) — 「양쪽 패배」가 아니라 「Host만 억울한 패배」. 같은 코드 경로이므로 한계 문구에 포함해 둘 것 |
| 정지 중 Host 정상 승자 발표를 Client가 놓치면 양쪽 패배 | 코드 경로 일치(무응답 3초 미만 성 파괴 → Host 정상 발표 → Client 복귀 시 기록 → 연결이 이미 끊겼다면 Judging → SelfLeft). 발표 RPC가 복귀 후 늦게라도 도착하는지는 NGO 미확인(Host 연결은 정상 종료 때만 끊김)이라 발생 조건은 실기 미확정 |
| FrameGap 2초 이상도 같은 기록 | 일치(`CheckFreeze`가 `AppPause`/`FrameGap` 같은 경로, `Source`로 구분). 새로 생기는 영향은 「그 구간이 판정까지 가면 SelfLeft」뿐 — 종전에도 Recovering 덮개는 같은 조건이었다 |

#### 발견 사항

| ID | 심각도 | 내용 | 재현 경로·근거 |
|---|---|---|---|
| BUG-1 | — | **CLOSED (정적)** — 위 1항. 실기 재현(Client 5초 백그라운드 + Host 성 파괴)으로 최종 확인 필요 | Watch 856·871·995, Sched 188 |
| BUG-2 | — | **CLOSED (정적)** — 위 2항. 지터 구간 성 파괴는 정상 승패 | Watch 1223~1278 |
| BUG-3 (신규) | Minor (설계 대가 — 규칙 12, 사용자 확인 필요) | 구간이 무응답 3.0초부터 열리므로, 끊김 시작 후 1.0~3.0초 사이(약 2초)의 성 파괴는 정상 승패로 처리된다. **Host 자기 쪽이 끊긴 경우:** Host가 Client 성을 이 창에 부수면 Host는 「승리」, Client는 15초 판정으로 「승리」(`OpponentLeft`) → **양쪽 승리**(BUG-1과 같은 모양, 창만 좁음). **Client 쪽이 끊긴 경우:** Host 성이 이 창에 무너지면 Host 패배 + Client 자기 확인 실패 패배 → 양쪽 패배. 수정 전에는 이 창이 무응답 1.0초(+첫 확인 결과) 이전뿐이었다(DOC-1) | Watch `FaultCastleRuleMinSilenceSec=3.0`, `CanOpenFaultCastleEpisode`. 이 창에도 성이 무너질 확률은 낮고 수정 전에도 더 좁게 존재했다. 값 3.0을 줄이면 지터 방지(BUG-2)와 맞바꿈 — 선택은 사용자 |
| DOC-4 (신규) | Minor (문서) | TC MULTI-1-C1·MULTI-2-C1/C2의 전제 「`DiagRev=6`」 · 기댓값(`SelfFaultEpisode Begin`의 `EpisodeSec` 0.0~0.1, Plan 13-6 경우 A/B 값)이 수정 뒤 값(`DiagRev=7`, `EpisodeSec`≈2.0, `MinSilenceSec=3.0`)과 어긋난다. 또 C1·C2 동작 1번이 「끈 직후 성이 무너지는」 경우를 FAIL로 읽을 여지가 있다 — 끈 뒤 3초 이상 지나 성이 무너져야 기댓값이 성립한다는 안내 필요. 코드의 주석(Watch 1296·1317)은 이미 갱신됨 | `Testcase.md` 204~, 388~, 506~518. 문서 담당 갱신 대상 |
| DOC-5 | Suggestion | `SelfPauseSec` 키가 `LinkWatchStart`(13.0 기준값)와 `LinkVerdict`(기록값)에서 뜻이 다름 | Watch 421 · 1593 |

#### 실기 없이는 판정 불가한 항목 (사용자 확인 필요)

- 수정분의 실제 Unity **컴파일 성공**.
- BUG-1 최종 재현: Client(실기기) 5초 백그라운드 + Host(에디터) 성 파괴 — 3초 이상 끊김 상태에서 성 파괴(Host `CastleDestroyedDuringPeerFault`, Client 복귀 후 `SelfFaultFromPause` → `LinkVerdict SelfLeft SelfPause=True`), 3초 미만 정지에서의 정상 흐름.
- 정지 중 NGO가 Host 정상 승자 발표를 복귀 뒤 전달하는지, 정지 구간의 UTP 연결 유지 여부.
- BUG-3 창(끊김 후 1~3초 성 파괴)의 허용 여부 — 사용자 판단.

---

### 문서 처리 기록 (document-manager, 2026-12-07) — DOC-1 ~ DOC-5

> 위 QA 절(qa-tester 기록)의 본문은 고치지 않았다. 문서 쪽 지적은 아래 위치에서 처리했다.

| ID | 처리 |
|---|---|
| DOC-1 | Plan 13-2 C 표 · 13-4 남는 예외 · 13-7 1번 · 10절 위험 표에 날짜 조각으로 정정 — 성 파괴가 정상 승패로 남는 창은 「`PendingProbe` 창」이 아니라 **수정 전에는 끊김 + 무응답 1.0초 + 첫 확인 결과까지**, **QA 수정(BUG-2) 뒤에는 무응답 3.0초 전까지**(앱 정지 복귀 기록이 있는 Host 자기 문제 구간은 예외) |
| DOC-2 | 「준비」 1번 · 3차 안내 · Plan 13-5의 커밋 상태를 현재 사실(`61006c4` 커밋, QA 수정 뒤 커밋은 메인 세션)로 고침. 띠 씬 배치 완료(`f8c7d0d`) 표시 |
| DOC-3 | 「공통」 · Plan 12-6 · 13-6에 `PendingProbeBannerMaxSec` 로그 표기가 `2.0`임을 날짜 조각으로 적음 |
| DOC-4 | MULTI-1-C1 · MULTI-2-C1 · MULTI-2-C2 전제(`DiagRev=7`)와 「끊은 뒤 3초 이상」 조건, 「TC별 확인 로그」 C1·C2 행, 「3차 정상 값」 머리, Plan 13-6 경우 A·B에 `EpisodeSec`≈2.0 · `MinSilenceSec=3.0`을 적음 |
| DOC-5 | 「공통」에 `SelfPauseSec` 두 뜻(기준값 / 기록값) 주석 |
| (참고) BUG-3 | 「허용 여부 — 사용자 판단」 항목은 사용자 승인으로 **알려진 한계**가 됐다(메인 세션 전달, 2026-12-07). 2단계에서 서버가 양쪽 보고와 근거로 「끊긴 쪽 패배」를 확정한다 — [Plan 14-3](Plan.md#14-3-bug-3--알려진-한계-사용자-승인) |
