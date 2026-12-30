# 다른 컨테이너에서 되살려 이어 돌리기

「타워 체력 2100 + 타워 잡는 유닛 + 앞에서 맞아 주는 곰」 시험(두 팔 H15 끔(지난 시험의 H15 그대로) · K15 켬)을 저장소에 올린 것만으로 되살리는 순서다. `C` = 저장소에 올린 폴더(collect.sh 로 모은 것), `S` = 새 작업 폴더(디스크 30GB 이상).

1. **소스 · 도구 · 기록:** `bash C/code/restore.sh C S`
   저장소의 지금 소스에 지난 차이를 차례로 얹는다: stall-fix.patch(12-25/16_03) → R.diff(12-26/05_45) → towercd.diff(12-26/19_45) → src-frame.diff(12-28/12_37) → src-home.diff(14_29) → src-value.diff(12-29/02_47) → src-bar.diff(05_50) → src-bear.diff(이번. 지난 시험 goldrun · minerun · towerrun · siegerun 의 차이까지 한 파일에 들어 있다). 「src-bar 지문 맞음(650개)」 · 「src-bear 지문 맞음(659개)」 · 「준비 지문 맞음」이 나와야 한다.
   저장소의 게임 소스가 그 뒤에 바뀌었다면 지문이 어긋난다. 그때는 2026-12-30 의 커밋에서 소스를 꺼내야 한다(git 명령은 사용자 지시 필요).
2. **네 줄 확인:** `cd S/bearrun; python3 -I check_run_bear.py test; python3 -I bearscore.py test; python3 -I mklists.py check; python3 -I mksched.py check`
3. **바탕 프로젝트 `S/base`:** 저장소를 `.git` · `Library` · `Logs` 빼고 베끼고, 그 위에 지난 소스를 덮고, AI 도우미의 체크포인트를 끈 뒤 한 번 임포트한다(약 10분).
   ```
   mkdir S/base; (cd /home/user/Hexiege && tar c --exclude=./.git --exclude=./Library --exclude=./Logs .) | tar x -C S/base
   cp -r S/barrun/src-bar/. S/base/
   sed -i 's/"CheckpointEnabled": *true/"CheckpointEnabled": false/' S/base/ProjectSettings/Packages/com.unity.ai.assistant/Settings.json
   xvfb-run -a /opt/unity/6000.3.5f2/Editor/Unity -batchmode -nographics -projectPath S/base -buildTarget Android -quit -logFile S/logs/base-import.log
   ```
   로그 끝에 「Exiting batchmode successfully now!」, `error CS` 0. 그 뒤로 `S/base` 는 고치지 않는다(두 사본의 아래층).
4. **사본 둘과 컴파일 · 회귀:** `S/bearrun/mount.sh` 다음 `regress_bear.sh 1 H15` · `regress_bear.sh 2 K15`(동시에 됨). `regress-bear.txt` 에 errorCS=0, PASS=24, FAIL=0.
5. **이어 돌리기:** `S/bearrun/resume_bear.sh x main`. 완주한 묶음(`main/final/*.done`)은 건너뛰고, 끊긴 묶음은 처음부터 다시 돌린다.
   기다리기 `wait_bear.sh <초> x main` · 중간 저장 `collect.sh <대상>` · 채점 `python3 -I bearscore.py score main > 채점.txt` · 따로 다시 센 것과 견주기 `python3 -I recount.py main 채점.txt`.
6. **지난 시험과 합친 초반 지표(192짝):** 지난 기록은 저장소의 `_Tasks/2026-12-30/03_29_balancing-tower-siege-role/analysis/run/records/main` 에 있다. 새 폴더에 베끼고 `gunzip final/*-units.jsonl.gz` 한 뒤
   `python3 -I bearscore.py early main <그 폴더> > 초반.txt` · 견주기 `python3 -I recount.py early main <그 폴더> 초반.txt`.

- 멈춤이 뜨면 `main/STOP-bear` 를 읽고 원인부터 찾는다. 검사 도구의 잘못으로 밝혀지면 고치고 `freeze.sh` → `recheck_bear.sh main <팔> <목록> "<까닭>"` → `STOP-bear` 를 옮긴 뒤 다시 5번.
- 검사의 전제는 `check_run_bear.py` 의 「가정:」 줄마다 어느 코드를 보고 확인했는지 적혀 있다. 건물 보호막(`bearlib.absorbed`), 시작 채굴소의 이른 첫 시도(`first_try`), 긴 프레임(`framelog.py`)은 지난 시험에서 고친 것 그대로다.
- 긴 프레임: 0.3334초를 넘겨 늦은 것은 전체 로그에서 잰 바로 그 프레임(`framelog.py`)이 설명할 때만 맞다고 한다. 긴 프레임의 합은 `python3 -I framelog.py sum main`.
- 2026-12-30 08:25 의 멈춤(K15-bear-x-10 「생산이 프레임 한 번보다 더 늦음 0.5000」)은 검사 도구의 잘못이었다. 정말로 0.6259초짜리 프레임 하나였는데 번호 줄이 다른 줄보다 먼저 찍혀 「프레임 하나」로 확인하지 못했다.
  폭은 그대로 두고 `framelog.py` 에 도장 증명을 더했다: 게임 시계 = 실제 시각 × 8 이라는 것을 경기마다 확인한 뒤, 번호 줄의 실제 시각으로 각 시계의 번호를 좁힌다. 이렇게 확인한 긴 프레임은 검사 결과에 「[도장 증명]」 줄로 남는다. 전제가 어긋난 경기에서는 쓰지 않고 「안 씀」이라고 적는다.
  함께 고친 읽기 잘못 둘: 플레이를 끝내는 정리 때의 `Now=0` 을 시계로 읽던 것, `UAS-PC-RECOVERY` 가 나중에 몰아 적는 옛 번호를 지금 번호로 읽던 것. 이 둘 때문에 744판 가운데 15판은 프레임을 하나도 못 쟀다.
  끝난 묶음과 지난 시험(siegerun · towerrun · minerun)을 다시 검사해 어긋남 0 이고, K15-bear-x-10 은 `recheck_bear.sh` 로 완주 처리했다(경기는 다시 돌리지 않음).
- 되살린 옛 묶음은 검사기 `check_run_bear.py` 로 다시 검사할 수 없다. 오류 줄을 전체 로그에서 세는데 그 로그는 올리지 않기 때문이다. 그때의 검사 결과는 `main/arm/*.check.txt` 에 있다. 채점(`bearscore.py`)은 그대로 된다.
- 전체 Unity 로그(`*/arm/*.log.gz`, `logs/`)에는 환경 변수가 찍힐 수 있다. 저장소에 올리지 않는다.
