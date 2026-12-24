#!/bin/bash
# 전체 로그에서 필요한 한 줄 기록만 추출한다. 사용: extract.sh <log.gz> <out>
zcat "$1" | LC_ALL=C grep -aE '^\[Balancing\] (Match|Done|PAY|MINE)|^\[[0-9:.]+\] .*(Stage=hp-dispatch|stage=hit,|Event=ImpactApplied|Event=ActivationConfirmed|MapPreparationSucceeded)' | sed -E 's/^\[([0-9:.]+)\] \[INFO\] \[[A-Za-z\/]+\] /@/; s/Solo=true, //; s/NativeCommand=.*Detail=[0-9]+, //; s/ReservedEpoch=.*LateMs=[^,]*, //' | gzip > "$2.gz"
