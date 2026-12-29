#!/bin/bash
# 준비 지문을 다시 만든다(도구나 소스를 고친 뒤 한 번). 판 목록의 지문(lists.md5)은 첫 경기 전에 만든 것을 그대로 쓴다.
D=/tmp/claude-0/-home-user/83fe20bf-8d26-5fc1-b2ef-9a7b90030702/scratchpad/valuerun; cd $D
md5sum -c --quiet lists.md5 && md5sum $D/src-value.md5 $D/lists.md5 $D/lists/* $D/variants/plan-costs.md $D/sched-*.txt $D/variants/*.asset $D/variants/orig/* $D/variants/costs.txt $D/*.sh $D/*.py $D/timescale > ready.md5 && md5sum ready.md5
