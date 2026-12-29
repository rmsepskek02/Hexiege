#!/bin/bash
# 준비 지문을 다시 만든다(도구나 소스를 고친 뒤 한 번). 판 목록의 지문(lists.md5)은 첫 경기 전에 만든 것을 그대로 쓴다. 경로는 모두 이 폴더에서 본 것이라 다른 컨테이너로 옮겨도 맞는다.
cd "$(dirname "$(readlink -f "$0")")" || exit 1; export LC_ALL=C
md5sum -c --quiet lists.md5 && md5sum src-tower.md5 lists.md5 lists/* maps/* mapgen/Program.cs mapgen/mapgen.csproj sched-*.txt variants/*.* variants/orig/* *.sh *.py timescale RESTORE.md > ready.md5 && md5sum ready.md5
