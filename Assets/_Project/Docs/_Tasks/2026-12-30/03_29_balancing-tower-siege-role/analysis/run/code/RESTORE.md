# 다른 컨테이너에서 되살려 이어 돌리기

「타워 체력 2배 + 종족별 타워 잡는 유닛」 시험(두 팔 H15 끔(지난 시험의 H15 그대로) · G15 켬)을 저장소에 올린 것만으로 되살리는 순서다. `C` = 저장소에 올린 폴더(collect.sh 로 모은 것), `S` = 새 작업 폴더(디스크 30GB 이상).

1. **소스 · 도구 · 기록:** `bash C/code/restore.sh C S`
   저장소의 지금 소스에 지난 차이를 차례로 얹는다: stall-fix.patch(12-25/16_03) → R.diff(12-26/05_45) → towercd.diff(12-26/19_45) → src-frame.diff(12-28/12_37) → src-home.diff(14_29) → src-value.diff(12-29/02_47) → src-bar.diff(05_50) → src-siege.diff(이번. 지난 시험 goldrun · minerun · towerrun 의 차이까지 한 파일에 들어 있다). 「src-bar 지문 맞음(650개)」 · 「src-siege 지문 맞음(657개)」 · 「준비 지문 맞음」이 나와야 한다.
   저장소의 게임 소스가 그 뒤에 바뀌었다면 지문이 어긋난다. 그때는 2026-12-29 의 커밋에서 소스를 꺼내야 한다(git 명령은 사용자 지시 필요).
2. **두 줄 확인:** `cd S/siegerun; python3 -I check_run_siege.py test; python3 -I siegescore.py test; python3 -I mklists.py check`
3. **바탕 프로젝트 `S/base`:** 저장소를 `.git` · `Library` · `Logs` 빼고 베끼고, 그 위에 지난 소스를 덮고, AI 도우미의 체크포인트를 끈 뒤 한 번 임포트한다(약 10분).
   ```
   mkdir S/base; (cd /home/user/Hexiege && tar c --exclude=./.git --exclude=./Library --exclude=./Logs .) | tar x -C S/base
   cp -r S/barrun/src-bar/. S/base/
   sed -i 's/"CheckpointEnabled": *true/"CheckpointEnabled": false/' S/base/ProjectSettings/Packages/com.unity.ai.assistant/Settings.json
   xvfb-run -a /opt/unity/6000.3.5f2/Editor/Unity -batchmode -nographics -projectPath S/base -buildTarget Android -quit -logFile S/logs/base-import.log
   ```
   로그 끝에 「Exiting batchmode successfully now!」, `error CS` 0. 그 뒤로 `S/base` 는 고치지 않는다(두 사본의 아래층).
4. **사본 둘과 컴파일 · 회귀:** `S/siegerun/mount.sh` 다음 `regress_siege.sh 1 H15` · `regress_siege.sh 2 G15`(동시에 됨). `regress-siege.txt` 에 errorCS=0, PASS=24, FAIL=0.
5. **이어 돌리기:** `S/siegerun/resume_siege.sh x main`. 완주한 묶음(`main/final/*.done`)은 건너뛰고, 끊긴 묶음은 처음부터 다시 돌린다.
   기다리기 `wait_siege.sh <초> x main` · 중간 저장 `collect.sh <대상>` · 채점 `python3 -I siegescore.py score main > 채점.txt` · 따로 다시 센 것과 견주기 `python3 -I recount.py main 채점.txt`.

- 멈춤이 뜨면 `main/STOP-siege` 를 읽고 원인부터 찾는다. 검사 도구의 잘못으로 밝혀지면 고치고 `freeze.sh` → `recheck_siege.sh main <팔> <목록> "<까닭>"` → `STOP-siege` 를 옮긴 뒤 다시 5번.
- 2026-12-30 04:3x 에 고친 것: 본 시험이 G15-siege-x-3 에서 멈춤. 까닭은 검사 도구의 틀린 전제(「AI 는 건물 보호막을 쓰지 않는다」). 초월 AI 의 「신목의 각성」이 건물마다 500 을 대신 받는다. 이제 검사가 그 경기의 `[SKILL-SHIELD]` 건물 줄로 타워마다 받은 양(아래 ~ 위)을 셈해 그 안일 때만 통과시킨다(`siegelib.absorbed`). `key.log` 에도 그 줄을 뽑는다. 옛 무늬로 뽑은 묶음은 `rekey_siege.sh <결과 폴더 이름>` 으로 채운다(전체 로그가 있을 때만). 게임 소스 · 배수 · 판 목록 · 로그 형식은 그대로다.
- 2026-12-30 05:4x 에 고친 것: 본 시험이 H15-siege-x-12 에서 멈춤. 시작 채굴소의 첫 시도가 부서진 때 뒤 19.520초였는데, 부서진 프레임이 0.506초로 길었던 것이고 게임의 시계는 20.026초를 채웠다. 이제 첫 시도가 아래 한계보다 이를 때만 `check_run_siege.py` 의 `first_try` 가 증명을 찾는다(바로 지었으면 GoneSec 와 잰 틈이 같음, 못 지었으면 늦은 생산과 같은 프레임 번호 · 실제 도장의 증명). 한계의 폭, 게임 소스, 로그 형식, 생산 늦음 검사는 그대로다. 설명한 수와 가장 긴 프레임이 검사 결과에 적힌다.
- 긴 프레임: 0.3334초를 넘겨 늦은 것은 전체 로그에서 잰 바로 그 프레임(`framelog.py`)이 설명할 때만 맞다고 한다. 긴 프레임의 합은 `python3 -I framelog.py sum main`.
- 되살린 옛 묶음은 검사기 `check_run_siege.py` 로 다시 검사할 수 없다. 오류 줄을 전체 로그에서 세는데 그 로그는 올리지 않기 때문이다. 그때의 검사 결과는 `main/arm/*.check.txt` 에 있다. 채점(`siegescore.py`)은 그대로 된다.
- 전체 Unity 로그(`*/arm/*.log.gz`, `logs/`)에는 환경 변수가 찍힐 수 있다. 저장소에 올리지 않는다.
