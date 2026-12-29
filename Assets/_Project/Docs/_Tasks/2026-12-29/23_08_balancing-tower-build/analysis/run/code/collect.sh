#!/bin/bash
# 사용: collect.sh <대상 폴더> — 중간 저장용. 완주한 묶음의 푸시 가능한 기록과 도구 · 코드를 대상 폴더로 모은다. 경기가 도는 동안 불러도 된다(읽기만 한다).
#   대상/code     도구, src-bar 와의 차이(src-tower.diff — 새 파일 포함), 지문, 판 목록, 맵 표, 값 표. 여기에 restore.sh 와 RESTORE.md 도 있다
#   대상/records  결과 폴더(check1 · main …)마다 final(완주한 묶음만) · arm(검사 결과 글자만) · 실행 기록
# 전체 Unity 로그에는 환경 변수(계정 정보)가 찍힐 수 있어 절대 넣지 않는다. 넣을 파일은 정해 둔 이름만 고르고(그 밖의 파일이 하나라도 섞이면 실패),
# 이메일 · 비밀번호 · 토큰 무늬를 압축까지 풀어 검사해 하나라도 있으면 대상 폴더를 건드리지 않고 실패한다. 찾은 값은 적지 않고 파일과 무늬 이름만 적는다.
. "$(dirname "$(readlink -f "$0")")/tower_lib.sh"; set -o pipefail; export LC_ALL=C; cd $D
[ -n "$1" ] || { echo "사용: collect.sh <대상 폴더>"; exit 1; }
SRCBAR=$S/barrun/src-bar; W=$(mktemp -d $D/.collect.XXXX) || exit 1; trap 'rm -rf $W' EXIT; mkdir -p $W/code/variants
die() { echo "모으기 실패: $*"; exit 1; }
md5sum -c --quiet ready.md5 || die "준비 지문과 다름(도구를 고쳤으면 freeze.sh 먼저)"
(cd src-tower && md5sum -c --quiet ../src-tower.md5) || die "src-tower 가 지문과 다름"
(cd $S && diff -ruN -x '*.meta' barrun/src-bar towerrun/src-tower | grep -v '^Only in'; true) | sed -E 's/^((---|\+\+\+) [^\t]*)\t.*/\1/' > src-tower.diff.new; [ -s src-tower.diff.new ] && mv src-tower.diff.new src-tower.diff || die "차이를 못 만듦"
cp *.sh *.py *.md *.md5 sched-*.txt regress-tower.txt timescale src-tower.diff $W/code/ && cp -r lists maps $W/code/ && cp variants/*.py variants/*.md variants/costs.txt $W/code/variants/ || die "도구 복사"
mkdir -p $W/code/mapgen && cp mapgen/Program.cs mapgen/mapgen.csproj $W/code/mapgen/ || die "맵 도구 복사"
n=0
for O in $D/*/; do r=$(basename $O); [ -d $O/final ] && [ -e $O/arm-runs-tower.txt ] || continue
  R=$W/records/$r; mkdir -p $R/final $R/arm; cp $O/arm-runs-tower.txt $R/; for f in $O/STOP-*; do [ -e $f ] && cp $f $R/; done
  for d in $O/final/*.done; do [ -e $d ] || continue; N=$(basename $d .done); n=$((n+1))
    cp $O/final/$N.jsonl $O/final/$N-summary.txt $O/final/$N.key.log.gz $O/final/$N.exit $O/final/$N.pay $O/final/$N.assets $d $R/final/ && gzip -9nc $O/final/$N-units.jsonl > $R/final/$N-units.jsonl.gz && cp $O/arm/$N.check.txt $R/arm/ || die "$r $N 복사"
  done
done
python3 -I - $W <<'PY' || die "비밀 값 무늬가 있거나 정해 둔 이름이 아닌 파일이 있음(위 목록). 대상 폴더는 그대로 둠"
import gzip,os,re,sys
W=sys.argv[1]; bad=0; n=0
NAME=re.compile(r'code/([\w-]+(\.before-[\w-]+)?\.(sh|py|md|md5|diff)|sched-[\w-]+\.txt|regress-tower\.txt|timescale|lists/tower-[\w-]+\.txt|maps/seeds\d+\.csv|mapgen/(Program\.cs|mapgen\.csproj)|variants/[\w.-]+\.(py|md|txt))|records/[\w-]+/(arm-runs-tower\.txt|STOP-[\w-]+|final/[HW]15-tower-[\w-]+(\.jsonl|-units\.jsonl\.gz|-summary\.txt|\.key\.log\.gz|\.exit|\.pay|\.assets|\.done)|arm/[HW]15-tower-[\w-]+\.check\.txt)')
PAT={'이메일':r'[\w.+-]+@[\w-]+\.[A-Za-z]{2,}','비밀번호 · 비밀 값':r'(?i)(pass(?:word|wd)?|secret|credential|api[_-]?key|private[_-]?key)["\']?\s*[=:]\s*["\']?[^\s"\'(){}\[\];,]{4,}','토큰 값':r'(?i)\b[\w-]*token["\']?\s*[=:]\s*["\']?[\w.\-]{12,}','Bearer':r'(?i)\bbearer\s+[\w.\-]{12,}','JWT':r'\beyJ[\w-]{10,}\.[\w-]{10,}','키 앞글자':r'\b(?:sk-[A-Za-z0-9-]{16,}|gh[pousr]_\w{20,}|github_pat_\w{20,}|AKIA[0-9A-Z]{16}|AIza[\w-]{30,}|xox[abpr]-[\w-]{10,})','PEM':r'-----BEGIN [A-Z ]*PRIV'+'ATE KEY','환경 변수 목록':r'(?m)^(?:PATH|HOME|SHELL|HOSTNAME)=/'}
C={k:re.compile(v) for k,v in PAT.items()}
for d,_,fs in os.walk(W):
    for f in fs:
        p=os.path.join(d,f); r=os.path.relpath(p,W); n+=1
        if not NAME.fullmatch(r): bad+=1; print('정해 둔 이름이 아님:',r); continue
        s=(gzip.open if f.endswith('.gz') else open)(p,'rt',errors='replace').read()
        for k,c in C.items():
            m=len(c.findall(s))
            if m: bad+=1; print(f'{r}: {k} 무늬 {m}곳')
print(f'비밀 값 검사: 파일 {n}개, 걸린 것 {bad}'); sys.exit(bool(bad))
PY
mkdir -p "$1" && cp -rf $W/code $W/records "$1"/ 2>/dev/null || { [ -d $W/records ] || cp -rf $W/code "$1"/; } || die "대상 폴더에 복사"
echo "모음: 완주한 묶음 $n개 · $(find "$1" -type f | wc -l)파일 · $(du -sh "$1" | cut -f1) → $1"
