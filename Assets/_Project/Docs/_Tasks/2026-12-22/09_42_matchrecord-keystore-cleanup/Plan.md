# Plan — 뮤즈 발견 4(전적 중복)·6(옛 키·빌드 산출물) 처리 (2026-12-22)

## 무엇을 왜 하나 (쉬운 설명)

뮤즈 테스트 보고의 남은 두 건을 고친다.
- **발견 4:** 경기 결과를 서버에 올리는 도중 앱이 꺼지면, 같은 경기가 두 번 세어질 수 있었다. 올린 결과를 하나씩 바로 지우도록 바꾼다.
- **발견 6:** 공개 저장소에 옛 서명 키 파일 1개와 빌드할 때마다 생기는 파일 718개가 올라가 있다. git 추적을 멈추고 다시 올라가지 않게 막는다.

조사·결정 근거는 [00_19 Research](../00_19_muse-findings-fixes/Research.md) 4·6절과 [00_19 Plan](../00_19_muse-findings-fixes/Plan.md) 4·6절(2026-12-22 사용자 승인 「추천대로 진행」)이다. 그 두 문서는 `claude/muse-findings-fixes` 브랜치에 있다.
사용자 지시: 「4번, 6번 시작해」(2026-12-22 09:40 KST).

- 브랜치: `claude/matchrecord-keystore-cleanup`, 기준 main `1418c4a`.
- 기준을 main 으로 고른 이유: `claude/muse-findings-fixes` 와 고치는 파일이 하나도 겹치지 않아, 두 브랜치를 어느 순서로 main 에 넣어도 충돌하지 않는다. 문서도 새 폴더라 겹치지 않는다.

## ⚠️ 기존 로직 비활성화 (WORKFLOW [4])

| 위치 | 하는 일 | 안전한 근거 | 방식 |
|---|---|---|---|
| `MatchRecordService.FlushPendingAsync` 끝 `if (changed) SaveQueue(queue);` | 반복 끝에 대기열을 한 번 저장 | 항목마다 `RemoveStoredRecord` 가 저장한다. 끝 저장이 남으면 반영 중 새로 들어온 결과를 옛 목록으로 덮어 지운다 | 주석 처리 |

## 변경

1. `Infrastructure/Cloud/MatchRecordService.cs` — 근거: [Network 규칙 4](../../../GameSystemRules/GameSystemRules_Network.md) 「경기 식별자로 같은 경기를 두 번 세지 않는다(멱등)」 「실패하거나 기록 중 앱이 종료되면 다음 접속 때 다시 기록한다」.
   - 항목 하나를 서버에 반영할 때마다 저장된 대기열을 다시 읽어 그 경기만 빼고 바로 저장(`RemoveStoredRecord`).
   - 강제 종료 뒤 남는 "반영했는데 대기열에 있는 항목"은 많아야 1건이고, 서버의 마지막 기록 식별자와 같아 건너뛴다.
   - 00_19 Plan 에 있던 `ForgetOwnerAsync`(계정 삭제 때 로컬 항목 정리)는 넣지 않았다 — 계정 삭제 규칙 6(AuthSystemRules, `claude/muse-findings-fixes`)이 "로컬 대기 항목은 지우지 않는다"로 정해졌다.
2. `.gitignore` — `*.keystore`, `*.jks`, `*_BackUpThisFolder_ButDontShipItWithYourGame/`, `*_BurstDebugInformation_DoNotShip/` 추가.
3. 추적 해제(`git rm --cached`, 파일은 작업 폴더에 남음): `hexiege-release.keystore`, `Build_BackUpThisFolder_ButDontShipItWithYourGame/` 717개, `Hexiege_BurstDebugInformation_DoNotShip/` 1개.
   - git 기록 재작성은 하지 않는다 — 등록된 업로드 키가 새 키(`9C:19:…:D6:5A`, 2026-12-22 goro 에서 `upload.aab` 지문 일치 확인)라 옛 키는 이미 교체됐다. GitHub 권고: 교체한 비밀은 기록 재작성이 대개 필요 없다.

## ⚠️ 받기(pull) 전 주의

이 커밋을 main 에 넣은 뒤 각 PC(goro, DESKTOP-NQ8IR46)에서 받으면, **그 PC 저장소 폴더 안의 `hexiege-release.keystore` 와 빌드 산출물 폴더가 지워진다.** 옛 키는 `D:\Projects\Hexiege\keys\hexiege-release.keystore` 로 옮겨 해시를 확인했다는 사용자 보고가 있다(어느 PC인지는 미기재). 다른 PC에도 사본이 필요하면 받기 전에 옮겨 둔다.

## 테스트 항목 ↔ 진단 로그

| 테스트 항목 | 로그 | 시점 | 정상 판정 값 |
|---|---|---|---|
| T6 전적 대기열 항목별 저장 | `[MUSE-1222] MatchRecordFlushSaved` (Dev, 임시) | 항목 반영 직후 | 항목마다 한 줄 `MatchId=…, Remaining=n` |
| 추적 해제 | (로그 없음) | — | `git ls-files` 에 keystore · 빌드 산출물 0개 |

강제 종료 중복 상황은 일부러 만들기 어렵다 — MPPM 멀티 한 판 뒤 전적이 정확히 1 늘고 T6 로그가 나오면 정상으로 본다.

## 미확인 (이 환경에 Unity 없음)

- 컴파일 확인 안 함.
- 실제 중복 방지 동작은 실기기 강제 종료 시나리오가 필요하다(판정 4단계 목록).
