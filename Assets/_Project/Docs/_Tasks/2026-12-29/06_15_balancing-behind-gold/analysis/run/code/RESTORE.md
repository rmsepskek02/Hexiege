# 다른 컨테이너에서 되살려 이어 돌리기

「밀린 쪽 골드 쓰기」 시험(두 팔 F15 끔 · N15 켬)을 저장소에 올린 것만으로 되살리는 순서다. `C` = 저장소에 올린 폴더(collect.sh 로 모은 것), `S` = 새 작업 폴더(디스크 30GB 이상).

1. **소스 · 도구 · 기록:** `bash C/code/restore.sh C S`
   저장소의 지금 소스에 지난 차이를 차례로 얹는다: stall-fix.patch(12-25/16_03) → R.diff(12-26/05_45) → towercd.diff(12-26/19_45) → src-frame.diff(12-28/12_37) → src-home.diff(14_29) → src-value.diff(12-29/02_47) → src-bar.diff(05_50) → src-gold.diff(이번). 「src-bar 지문 맞음(650개)」 · 「src-gold 지문 맞음(651개)」 · 「준비 지문 맞음」이 나와야 한다.
   저장소의 게임 소스가 그 뒤에 바뀌었다면 지문이 어긋난다. 그때는 2026-12-29 의 커밋에서 소스를 꺼내야 한다(git 명령은 사용자 지시 필요).
2. **두 줄 확인:** `cd S/goldrun; python3 -I check_run_gold.py test; python3 -I goldscore.py test; python3 -I mklists.py check`
3. **바탕 프로젝트 `S/base`:** 저장소를 `.git` · `Library` · `Logs` 빼고 베끼고, 그 위에 지난 소스를 덮고, AI 도우미의 체크포인트를 끈 뒤 한 번 임포트한다(약 10분).
   ```
   mkdir S/base; (cd /home/user/Hexiege && tar c --exclude=./.git --exclude=./Library --exclude=./Logs .) | tar x -C S/base
   cp -r S/barrun/src-bar/. S/base/
   sed -i 's/"CheckpointEnabled": *true/"CheckpointEnabled": false/' S/base/ProjectSettings/Packages/com.unity.ai.assistant/Settings.json
   xvfb-run -a /opt/unity/6000.3.5f2/Editor/Unity -batchmode -nographics -projectPath S/base -buildTarget Android -quit -logFile S/logs/base-import.log
   ```
   로그 끝에 「Exiting batchmode successfully now!」, `error CS` 0. 그 뒤로 `S/base` 는 고치지 않는다(두 사본의 아래층).
4. **사본 둘과 컴파일 · 회귀:** `S/goldrun/mount.sh` 다음 `regress_gold.sh 1 F15` · `regress_gold.sh 2 N15`(동시에 됨). `regress-gold.txt` 에 errorCS=0, PASS=24, FAIL=0.
5. **이어 돌리기:** `S/goldrun/resume_gold.sh x main`. 완주한 묶음(`main/final/*.done`)은 건너뛰고, 끊긴 묶음은 처음부터 다시 돌린다.
   기다리기 `wait_gold.sh <초> x main` · 중간 저장 `collect.sh <대상>` · 채점 `python3 -I goldscore.py score main`.

- 멈춤이 뜨면 `main/STOP-gold` 를 읽고 원인부터 찾는다. 검사 도구의 잘못으로 밝혀지면 고치고 `freeze.sh` → `recheck_gold.sh main <팔> <목록> "<까닭>"` → `STOP-gold` 를 옮긴 뒤 다시 5번.
- 2026-12-29 10시쯤(UTC) 검사기를 고쳤다. 프레임 하나를 게임 시간 0.3334초까지로 본 것이 틀려 N15-gold-x-4 에서 잘못 멈췄다(그 기록은 `main/STOP-old-longframe`). 이제 0.3334초를 넘으면 전체 로그에서 잰 바로 그 프레임(`framelog.py`)이 설명할 때만 맞다고 한다. 게임 소스 · 목록 · 판정 선은 그대로다. 긴 프레임의 합은 `python3 -I framelog.py sum main`.
- 되살린 옛 묶음은 검사기 `check_run_gold.py` 로 다시 검사할 수 없다. 오류 줄을 전체 로그에서 세는데 그 로그는 올리지 않기 때문이다. 그때의 검사 결과는 `main/arm/*.check.txt` 에 있다. 채점(`goldscore.py`)은 그대로 된다.
- 전체 Unity 로그(`*/arm/*.log.gz`, `logs/`)에는 환경 변수가 찍힐 수 있다. 저장소에 올리지 않는다.
