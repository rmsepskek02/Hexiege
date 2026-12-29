#!/bin/bash
# 사용: restore.sh <모아 둔 폴더(collect.sh 의 대상)> <새 작업 폴더 S> — 다른 컨테이너에서 저장소만으로 소스 · 도구 · 기록을 되살린다. Unity 는 켜지 않는다. 남은 순서는 RESTORE.md.
#   만드는 것: S/towerrun(도구 · src-tower · 기록), S/barrun/src-bar(지난 시험의 소스). 소스는 지문(md5)이 모두 맞아야 성공이다.
set -e; export LC_ALL=C
C=$(readlink -f "$1"); mkdir -p "$2"; S=$(readlink -f "$2"); G=$S/towerrun; H=/home/user/Hexiege; T=$H/Assets/_Project/Docs/_Tasks; A=analysis/code
[ -s $C/code/ready.md5 ] && [ ! -e $G ] || { echo "모아 둔 폴더가 아니거나 이미 towerrun 이 있음"; exit 1; }
mkdir -p $G/logs $S/barrun $S/logs; cp -r $C/code/. $G/
# 1) 지난 시험의 소스: 저장소의 현재 소스에 지난 시험들의 차이를 차례로 얹는다
B=$(echo $T/2026-12-29/05_50_*/$A); X=$S/barrun/src-bar; rm -rf $X; mkdir -p $X
sed 's/^[0-9a-f]*  *\*\?\(\.\/\)\?//' $B/src-bar.md5 | while IFS= read -r f; do [ -e "$H/$f" ] && (cd $H && cp --parents "$f" $X/); done || true
p() { (cd $X/${3:-.} && patch -s --no-backup-if-mismatch -p$1 < "$2") || { echo "차이를 못 얹음: $2"; exit 1; }; echo "얹음 $(basename $2)"; }
p 1 $(echo $T/2026-12-25/16_03_*/analysis/stall-fix.patch); p 1 $(echo $T/2026-12-26/05_45_*/$A/R.diff); p 1 $(echo $T/2026-12-26/19_45_*/$A/variants/towercd.diff) Assets/_Project/Tests/Editor
p 2 $(echo $T/2026-12-28/12_37_*/$A/src-frame.diff); p 2 $(echo $T/2026-12-28/14_29_*/$A/src-home.diff); p 2 $(echo $T/2026-12-29/02_47_*/$A/src-value.diff); p 2 $B/src-bar.diff
(cd $X && md5sum -c --quiet $B/src-bar.md5) && echo "src-bar 지문 맞음($(wc -l < $B/src-bar.md5)개)"
# 2) 이번 시험의 소스 = src-bar + 이번 차이
cp -r $X $G/src-tower; find $G/src-tower -name '*.cs.meta' -delete; (cd $G/src-tower && patch -s --no-backup-if-mismatch -p2 < $G/src-tower.diff && md5sum -c --quiet $G/src-tower.md5) && [ $(find $G/src-tower -type f | wc -l) = $(wc -l < $G/src-tower.md5) ] && echo "src-tower 지문 맞음($(wc -l < $G/src-tower.md5)개)"
# 3) 팔의 설정 파일과 준비 지문
mkdir -p $G/variants/orig; for f in UnitStatsConfig BuildingStatsConfig GameConfig AIScenarioConfig_Transcendence AIScenarioConfig_Spirit; do cp $H/Assets/_Project/Resources/Config/$f.asset $G/variants/orig/; done
python3 -I $G/variants/make_tower_variants.py make; (cd $G && md5sum -c --quiet ready.md5) && echo "준비 지문 맞음"
# 4) 완주한 묶음의 기록. 이어 돌리기 · 멈춤 확인 · 채점기는 풀린 유닛 기록을 읽는다
for d in $C/records/*/; do [ -d $d ] || continue; r=$G/$(basename $d); mkdir -p $r/arm; cp -r $d/. $r/; gunzip -f $r/final/*-units.jsonl.gz; echo "기록 $(basename $d): 완주 $(ls $r/final/*.done | wc -l)묶음"; done
echo "되살림 끝 → $G (다음은 RESTORE.md 3번부터)"
