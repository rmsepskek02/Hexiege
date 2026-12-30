# 지난 시험의 채점 출력(score-main.txt)과 새 채점기가 같은 기록에서 낸 출력의 팔들의 값이 글자까지 같은지 견준다.  python3 -I cmp_score.py <지난 출력> <새 출력>
import re,sys
def parse(f):
    """(절, 줄 이름, 같은 이름의 몇 번째) → {팔: 값 글자}. 짝 절과 팔별 토막은 그대로 한 줄"""
    o={}; sec='main'; arm=None; seen={}
    def put(k,v): n=seen[sec,arm,k]=seen.get((sec,arm,k),0)+1; o[sec,arm,k,n]=v
    for l in open(f):
        l=l.rstrip('\n'); m=re.match(r'── (\w+) - (\w+):',l)
        if m: sec=f'{m[2]}>{m[1]}'; arm=None; continue
        if l.startswith('====='): sec='five'; arm=None; continue
        if l.startswith('◆'): sec='sub'; arm=None; continue      # 이번에 더한 토막(고른 짝만의 비교)
        m=re.match(r'\[(행동|더 짓기)\] (\w+): (.*)',l)
        if m: arm=m[2]; put(m[1],m[3]); continue
        m=re.match(r'\s+(M\d+|[A-Z]15): (.*)',l)
        if m: put('arm:'+m[1],m[2]); continue
        if ' | ' in l:
            arm=None; h,*c=l.split(' | '); put(h,{x.split()[0]:x for x in c})
        elif l.startswith('   '): h=l.strip(); put(h.split(':')[0] if sec!='main' else h.split()[0],h)
        else: arm=None
    return o
A,B=parse(sys.argv[1]),parse(sys.argv[2]); n=bad=0; W=sorted({a for v in A.values() if isinstance(v,dict) for a in v if re.fullmatch(r'[A-Z]\d\d',a)})
for k,v in A.items():
    sec,arm,h,_=k
    if sec not in('main','five','sub',*(f'{a}>{b}' for a in W for b in W)) or arm and arm not in W or h.startswith('arm:') and h[4:] not in W: continue
    for a in(W if isinstance(v,dict) else (None,)):
        x=v.get(a) if a else v; y=B.get(k); y=y.get(a) if a and y else y; n+=1
        if x!=y: bad+=1; print('다름',k,'\n   지난',x,'\n   새  ',y)
print(f'견준 값 {n}개 · 다름 {bad}'); sys.exit(bool(bad) or n<200)
