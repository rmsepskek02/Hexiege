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

아래 TC를 순서대로 진행하고, 각 TC의 「결과」 칸에 본 것을 적어 주세요. 진단 로그는 사용자가 보지 않아도 됩니다 — 테스트가 끝나면 로그 ZIP 하나만 올려 주시면 AI가 확인합니다.

용어:

- **오버레이** — 화면 전체를 덮는 반투명 막과 가운데 「네트워크 지연」(앱에서 막 돌아온 경우 「연결 복구 중」). 게임 조작이 막히고 **설정 버튼만** 눌린다.
- **띠** — 화면 위쪽의 「상대 연결 지연」 알림. **조작을 막지 않는다.**
- 시나리오 원본: [Plan 7-4](Plan.md#7-4-2차-테스트-시나리오-2026-11-26). 로그 판정 기준: [Plan 12절](Plan.md#12-2차-수정-2026-11-26)의 12-7 「구현 확정」 표.

---

## 준비

### 1. 빌드와 씬 준비 (한 번만)

1. PC에서 브랜치 `claude/ingame-disconnect-measure`를 받는다(커밋 `de2a55c` 기준).
2. Unity를 열고 컴파일이 끝날 때까지 기다린다. 컴파일 오류가 나면 다음으로 넘어가지 말고 오류 내용을 알려 준다.
3. 메뉴 **`Hexiege/Setup/Network Lag Banner - Place In Game Scene`** 을 실행한다.
   - 결과 창에 「NetworkLagBanner 생성 … 씬 저장 완료」가 뜨면 된다. 다시 실행해도 안전하다.
   - 1차 때 실행한 덮개(오버레이) 메뉴는 **다시 실행하지 않아도 된다.**
4. 씬 변경을 커밋·푸시한다.
5. **Development 빌드**로 실기기에 설치한다(진단 로그가 개발 빌드에서만 남는다).

> **[2026-12-07 3차] 다시 빌드해야 합니다.** 3차 수정 코드는 아직 커밋되지 않았고 컴파일도 돌리지 않았습니다. 3차 코드를 받은 뒤 Unity에서 **컴파일이 오류 없이 끝나는지 먼저 확인**하고(오류가 나면 멈추고 알려 준다), Development 빌드를 새로 만들어 실기기에 설치한다. 이번 빌드의 로그에는 `DiagRev=6`이 찍혀야 한다(종전 빌드 `16a5bd6a`는 3차 수정 전 빌드다). 띠 배치 메뉴(위 3번)는 다시 실행하지 않아도 된다.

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

### MULTI-1-S3: 실기기 10초 백그라운드

> **[2026-12-07 3차]** 3차 수정과 무관(띠 비대상) — 재실행 불필요. 아래 결과 칸은 그대로 둔다.

**전제:** 1회차 구성. 새 경기 시작 후 30초가 지났다.

**동작:**
1. 실기기에서 홈 버튼으로 앱을 내리고 10초 기다린다.
2. 앱으로 돌아온다.

**기댓값:**
- MULTI-1-S2와 같다(실기기 「연결 복구 중」 → 이어짐, 에디터 오버레이 → 즉시 사라짐, 그동안 경기 정지).

**결과:** 기댓값과 동일 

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

### MULTI-1-S5: 와이파이·데이터 5초 끔

**전제:** 1회차 구성. 새 경기 시작 후 30초가 지났다.

**동작:**
1. 실기기에서 와이파이와 모바일 데이터를 모두 끈다.
2. 5초 뒤 둘 다 다시 켠다.

**기댓값:**
- 실기기: ~~처음에는 조작을 막지 않는 띠가 뜨고, **2초 안에** 오버레이로 바뀐다.~~ **[2026-12-07 3차 정정 — 종전 문구는 구현과 달랐음: 띠 없이 곧바로(보통 0.1초 안) 오버레이가 뜬다. 「상대 연결 지연」 띠가 잠깐이라도 보이면 FAIL]** 연결이 돌아오면 사라지고 경기가 이어진다. 게임 연결이 돌아오지 않으면 약 15초 뒤 「연결이 끊겼습니다」가 나와야 하며, **「승리」가 나오면 안 된다**(1차에서 양쪽이 모두 「승리」를 본 문제).
- 에디터: 오버레이 → 연결이 돌아오면 사라지고 이어진다. 돌아오지 않으면 약 15초 뒤 「승리」.

**결과:** 실기기는 네트워크 지연이 나오면서 조작이 불가능했고 와이파이 연결이 되면 바로 시작가능했다. 에디터도 동일하나, 실기기는 네트워크 지연이 나온 상황에서 게임이 진행되었고 에디터는 멈췄으며, 복구되면서 동기화됐다 띠배치관련 작업을 UI 진행했으나 현상은 바뀌지 않았음

### MULTI-1-S6: 와이파이·데이터 30초 끔

**전제:** 1회차 구성. 새 경기 시작 후 30초가 지났다.

**동작:**
1. 실기기에서 와이파이와 모바일 데이터를 모두 끈다.
2. 30초 동안 끈 채로 둔 뒤 다시 켠다.

**기댓값:**
- 실기기: ~~띠 → 2초 안에 오버레이~~ **[2026-12-07 3차 정정: 띠 없이 곧바로 오버레이 — S5와 같음]** → 15초 안팎에 「연결이 끊겼습니다」 → 로비. (인터넷이 꺼진 동안은 로비 화면이 제대로 동작하지 않을 수 있다 — 관찰만 한다.)
- 에디터: 오버레이 → 약 15초 뒤 「승리」와 「상대방이 떠났습니다」 → 로비.

**결과:** 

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

### MULTI-1-C1: 끊긴 Host가 그 사이 상대 성을 부수면 Host 패배 **[2026-12-07 3차 신규]**

**전제:** 1회차 구성(실기기 Host, 에디터 Client). 3차 빌드(`DiagRev=6`). 실기기(Host) 병력을 에디터(Client) 성 바로 근처까지 보내 **성을 공격하기 시작한** 상태다(성 체력이 많이 깎여 있으면 더 좋다).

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

**결과:**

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

### MULTI-2-S2: 실기기 5초 백그라운드

**전제:** 2회차 구성. 새 경기 시작 후 30초가 지났다.

**동작:**
1. 실기기에서 홈 버튼으로 앱을 내리고 5초 기다린다.
2. 앱으로 돌아온다.

**기댓값:**
- 실기기: 돌아왔을 때 「연결 복구 중」이 잠깐 보였다가 경기가 이어진다.
- 에디터: 띠가 뜨고 **[2026-12-07 3차 정정: 확인 결과(성공) 뒤에. 결과 전에는 표시 없음]**, 실기기가 돌아와 신호가 오면 곧바로 사라진다. 그동안 에디터 경기는 **멈추지 않고 계속 진행**된다.

**결과:**

### MULTI-2-S3: 실기기 10초 백그라운드

**전제:** 2회차 구성. 새 경기 시작 후 30초가 지났다.

**동작:**
1. 실기기에서 홈 버튼으로 앱을 내리고 10초 기다린다.
2. 앱으로 돌아온다.

**기댓값:**
- MULTI-2-S2와 같다(실기기 「연결 복구 중」 → 이어짐, 에디터 띠 → 즉시 사라짐, 에디터 경기 계속 진행).

**결과:**

### MULTI-2-S4: 실기기 20초 백그라운드

**전제:** 2회차 구성. 새 경기 시작 후 30초가 지났다.

**동작:**
1. 실기기에서 홈 버튼으로 앱을 내리고 20초 기다린다.
2. 앱으로 돌아온다.

**기댓값:**
- 실기기: 돌아오자마자 「연결이 끊겼습니다」(승패 글자 없음) → 로비.
- 에디터: 띠 → 약 15초 뒤 「승리」와 「상대방이 떠났습니다」 → 로비.

**결과:**

### MULTI-2-S5: 와이파이·데이터 5초 끔

**전제:** 2회차 구성. 새 경기 시작 후 30초가 지났다.

**동작:**
1. 실기기에서 와이파이와 모바일 데이터를 모두 끈다.
2. 5초 뒤 둘 다 다시 켠다.

**기댓값:**
- 실기기: 오버레이 → 연결이 돌아오면 사라지고 이어진다. 게임 연결이 돌아오지 않으면 「연결이 끊겼습니다」.
- 에디터: 띠 → 연결이 돌아오면 사라지고 이어진다(돌아오지 않으면 약 15초 뒤 「승리」).

**결과:**

### MULTI-2-S6: 와이파이·데이터 30초 끔

**전제:** 2회차 구성. 새 경기 시작 후 30초가 지났다.

**동작:**
1. 실기기에서 와이파이와 모바일 데이터를 모두 끈다.
2. 30초 동안 끈 채로 둔 뒤 다시 켠다.

**기댓값:**
- 실기기: 오버레이 → 15초 안팎에 「연결이 끊겼습니다」 → 로비.
- 에디터: 띠 → 약 15초 뒤 「승리」 → 로비.

**결과:**

### MULTI-2-S7: 끊긴 실기기에서 포기

**전제:** 2회차 구성. 새 경기 시작 후 30초가 지났다.

**동작:**
1. 실기기에서 와이파이와 모바일 데이터를 모두 끈다.
2. 실기기에 오버레이가 뜨면 설정 버튼 → 포기 → 확인을 누른다.

**기댓값:**
- 실기기: 확인을 누르자마자 「연결이 끊겼습니다」 → 로비.
- 에디터: 띠 → 약 15초 뒤 「승리」.

**결과:**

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

### MULTI-2-C1: 끊긴 Client의 병력이 Host 성을 부수면 Client 패배 **[2026-12-07 3차 신규]**

**전제:** 2회차 구성(실기기 Client, 에디터 Host). 3차 빌드(`DiagRev=6`). 실기기(Client) 병력이 에디터(Host) 성을 **공격하고 있는** 상태다(성 체력이 많이 깎여 있으면 더 좋다).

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

**결과:**

### MULTI-2-C2: 끊긴 Client의 성이 무너지면 Host 승리 **[2026-12-07 3차 신규]**

**전제:** 2회차 구성(실기기 Client, 에디터 Host). 3차 빌드(`DiagRev=6`). 에디터(Host) 병력이 실기기(Client) 성을 **공격하고 있는** 상태다.

**동작:**
1. 에디터 병력이 실기기 성을 공격하는 중에, 실기기에서 와이파이와 모바일 데이터를 모두 끈다.
2. 끈 채로 둔다. 에디터에서는 공격을 계속한다(띠가 떠 있어도 조작이 된다).
3. 양쪽 화면을 1분 이상 지켜본다.

**기댓값:**
- **끊긴 동안 실기기 성이 무너진 경우:**
  - 에디터(Host): 「승리」와 「상대방이 떠났습니다」 → 로비.
  - 실기기(Client): 화면은 멈춘 채 오버레이(성이 무너지는 모습은 보이지 않을 수 있다) → 15초 안팎에 「연결이 끊겼습니다」 → 로비.
- **15초 안에 성이 무너지지 않은 경우:** 관찰 — 결과 칸에 「성 안 무너짐」과 본 흐름을 적는다.

**결과:**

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

---

## 결과 기록 방법

각 TC의 「결과:」 뒤에 아래처럼 적어 주세요. 문장이 서툴러도 괜찮고, 본 그대로 적는 것이 가장 좋습니다.

- **기댓값과 같으면:** `PASS`
- **기댓값과 다르면:** `FAIL — ` 뒤에 실제로 본 것. 예: `FAIL — 에디터에 띠가 아니라 오버레이가 떴고 조작이 막힘`
- **대체로 맞지만 애매하면:** `CONDITIONAL PASS — ` 뒤에 애매했던 점. 예: `CONDITIONAL PASS — 띠가 2~3번 깜빡였음`
- **관찰 항목(MULTI-1-S10, MULTI-2-S10, MULTI-2-F1의 실기기 쪽):** `관찰 — ` 뒤에 본 것과 대략의 시간. 예: `관찰 — 켠 뒤 약 2초 뒤 건물이 지어짐`
- **[2026-12-07 3차] MULTI-1-C1, MULTI-2-C1, MULTI-2-C2에서 성이 무너지지 않았으면:** `관찰 — 성 안 무너짐` 뒤에 본 흐름.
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

- 검색어 `Diag=Disconnect`, 이번 회차만 `DiagRev=3` **[2026-12-07 3차: `DiagRev=6`]**. 접두어 `[DISC-DIAG]`.
- 경기마다 양쪽에 `LinkWatchStart` 1줄(`HeartbeatSec=0.5`, `DelaySilenceSec=1.0`, `JudgeSec=15.0`, `SelfPauseSec=13.0`, `ProbeIntervalSec=4.0`, `PendingProbeBannerMaxSec=2.000` 등) — 2차 값으로 도는지. **[2026-12-07 3차: + `SelfFaultCastleRule=Voided`, `PeerFaultCastleRule=PeerLoses`]**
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
| MULTI-1-C1 **[2026-12-07 3차]** | 실기기(Host): `SelfFaultEpisode`, `CastleDestroyedDuringSelfFault`, `ResultShown`, `DeferredShutdown`. 에디터(Client): `LinkVerdict`, `ResultShown` | Plan 13-6 경우 A — 실기기 `SelfFaultEpisode Begin Reason=SelfProbeFailed`(`EpisodeSec` 0.0~0.1) → `CastleDestroyedDuringSelfFault Verdict=SelfLeft` → `ResultShown IsWin=False Cause=SelfFaultCastleVoided Countdown=30` → `DeferredShutdown Found=True`. 에디터 `Verdict=OpponentLeft`, `ResultShown IsWin=True Cause=OpponentLeft`. 실기기 `IsWin=True`면 FAIL. 성 미파괴면 경우 E(`EndBy=Verdict`) |
| MULTI-2-C1 **[2026-12-07 3차]** | 에디터(Host): `PeerFaultEpisode`, `CastleDestroyedDuringPeerFault`, `ResultShown`. 실기기(Client): `LinkVerdict`, `ResultShown` | Plan 13-6 경우 B — 에디터 `PeerFaultEpisode Begin Reason=PeerSide` → `CastleDestroyedDuringPeerFault Verdict=OpponentLeft Cause=PeerFaultCastle` → `ResultShown IsWin=True Cause=PeerFaultCastle`. 실기기 `Verdict=SelfLeft`, `ResultShown IsWin=False Cause=SelfDisconnected`. 실기기 `SelfFaultEpisode`·`PeerFaultEpisode`·`CastleDestroyedDuring*` 0줄 |
| MULTI-2-C2 **[2026-12-07 3차]** | MULTI-2-C1과 같음 | Plan 13-6 경우 B — MULTI-2-C1과 같은 값. 무너진 성이 다르므로 `DestroyedSide` 값만 MULTI-2-C1과 달라야 한다(`Opponent\|Own` 중 어느 쪽이 기록되는지 대조) |
| MULTI-V1 | `LinkDelayEnter`, `LinkDelayExit`, `LinkDelaySummary` | 진입 `SilenceSec` 1.0~1.1, 해제 `ExitBy=Signal`(T-21). 깜빡임은 `ShortDelayCount`로 관찰(한계 6). 배치·겹침·반투명은 로그로 판정 불가(T-15) — 사용자 관찰값 사용 |

### 3차 정상 값 — 경우 A~G **[2026-12-07 3차, `DiagRev=6`]**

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
