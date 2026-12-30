# 전체 Unity 로그에서 「실제로 잰 프레임 길이」를 꺼낸다. 읽기만 한다. check_run_bear.py 가 쓴다.
#   python3 -I framelog.py sum <결과 폴더>                 팔마다 합(묶음의 검사 결과 글자에 남긴 줄만 읽으므로 전체 로그가 없어도 된다)
#   python3 -I framelog.py <전체 로그.gz> <그 묶음의 .jsonl>    경기마다 요약을 보여 준다(로그 내용은 찍지 않는다)
#
# 왜 필요한가: 게임은 프레임 단위로만 나아가므로 어떤 일이든 「그 일이 적힌 프레임 하나」만큼 늦게 적힐 수 있다. 8배속에서는 PC 가 잠깐 버벅이면 그 한 프레임이
#   게임 시간으로 0.334초(TimeManager 의 Maximum Allowed Timestep)를 넘기도 한다. 이 파일은 정말 그런 프레임이 그 순간에 있었는지를 기록으로 확인한다.
# 무엇으로 재나:
#   시계 = Now= · LocalNow= (Time.timeAsDouble, 프레임마다 하나의 값). 하네스 줄의 T= 는 같은 시계에서 경기 시작 시각(off)을 뺀 값이라 off 를 맞춰 함께 쓴다.
#   번호 = Frame= (Time.frameCount). 시계 a 가 찍힌 데까지 본 가장 큰 번호 f 와, 다음 시계 b 부터 본 가장 작은 번호 g 가 g-f=1 이면 a → b 는 틀림없이 프레임 하나다.
# 도장 증명[2026-12-30 더함]: 번호만으로 「프레임 하나」가 안 가려지는 틈을, 로그 줄 앞의 실제 시각 [시:분:초.1/1000]으로 더 좁힌다. 폭(FRAME 등)은 넓히지 않는다.
#   게임 시계는 프레임이 시작할 때 한 번 정해지고 실제 시간 × 배속만큼 나아간다. 그래서 경기마다 기준 하나(경기 시각 0 의 실제 시각)만 알면 모든 프레임이 실제로 언제 시작했는지 안다.
#   번호 f 인 줄이 그 시작보다 뒤에 찍혔으면 그 프레임의 번호는 f 이하이고, 앞에 찍혔으면 f 보다 크다(번호는 커지기만 하므로). 이웃한 두 시계의 번호가 1 차이로 좁혀지면 틈은 프레임 하나다.
#   이렇게 확인한 긴 프레임은 「[도장 증명]」 줄로 하나씩 이름을 적어 남긴다.
#   전제는 경기마다 스스로 확인한다(stamp): 모든 시계의 도장이 기준 하나로 설명되어야 한다. 한 자리라도 어긋나면(버벅임으로 게임 시간이 덜 감, 실제 시계가 고쳐짐 등) 그 경기에서는 도장을 아예 쓰지 않는다.
#   처음 만들 때 있던 전체 로그 128묶음 744판에서 어긋난 판 0, 기준을 가두는 폭은 가장 넓은 판도 0.0017초, 번호를 이미 아는 301,766자리에서 도장이 말한 번호가 틀린 것 0 이었다.
#   「Prod 줄 바로 앞의 번호 = 그 프레임의 번호」는 쓰지 않는다: 하네스 줄은 프레임이 끝난 뒤에 찍히지만, 번호 줄이 없는 프레임도 있어 앞 번호가 더 옛 프레임의 것일 수 있다.
# 셋으로 가른다: ① 이웃한 두 시계의 사이가 0.334초 이하 = 그 안에 긴 프레임이 있을 수 없음  ② 넘고 프레임 하나로 확인됨 = 긴 프레임  ③ 넘지만 확인 안 됨(그 사이에 기록이 없었거나 여러 프레임).
#   ③ 은 긴 프레임으로 세지 않고, 이상을 풀어 주는 근거로도 쓰지 않는다. 그 시간이 얼마인지는 따로 적는다. 경기와 경기 사이는 아예 넣지 않는다.
import bisect,gzip,json,re,sys
if __name__=='__main__': sys.stdout.reconfigure(line_buffering=True)
LONG=.334
TRUNC=.0012    # 도장은 1/1000초 아래를 버리고(.001) T 는 셋째 자리에서 반올림된다(.0012/8). 전제가 맞아도 이만큼은 어긋나 보일 수 있다
STEP=.002      # 도장 증명에서 「앞」 · 「뒤」라고 말하기 전에 비워 두는 여유(TRUNC 보다 크게). 크게 잡을수록 증명이 어려워진다
EPS=.0012      # T 는 셋째 자리에서 반올림되므로 같은 프레임의 두 값이 이만큼까지 다를 수 있다
STAMP=re.compile(r'^\[(\d\d):(\d\d):(\d\d\.\d{3})\]'); CLOCK=re.compile(r'(?<![A-Za-z])(?:LocalNow|Now)=(\d+\.?\d*)'); NUM=re.compile(r'(?<![A-Za-z])[Ff]rame=(\d+)')
LINE=re.compile(r'^\[(?:Balancing|FRAME|HOMEDEF|EXTRA|HOMEMINE|SIEGE|BEAR|SUDDEN)\] (\S+)'); MATCH=re.compile(r' Match=(\S+)'); TIME=re.compile(r' T=(\d+(?:\.\d+)?)(?= |$)')
FINE=re.compile(r'^\[(?:HOMEDEF|EXTRA|HOMEMINE|SIEGE|BEAR|SUDDEN)\] |^\[FRAME\] (?:Prod|Pay) |^\[Balancing\] RET(?:HIT|DEATH) ')      # T 를 셋째 자리까지, 그 프레임의 시계로 적는 줄. State · Income 의 T 는 정각(목표 시각)이라 뺀다
class Frames:
    """한 경기의 시계. t = 경기 시각으로 바꾼 시계 값들, one[i] = t[i-1] → t[i] 가 프레임 하나로 확인됐는가"""
    def __init__(s,ev,dur,scale=None):
        # ev = [('N',시계) | ('T',경기 시각) | ('F',번호) | ('R',바로 앞 시계 줄의 실제 시각 도장, 초) | ('G',(번호, 그 번호 줄의 도장))] 기록된 차례대로. scale = 배속(주면 도장 증명을 쓴다)
        s.by=[]; s.spare=None; G=[v for k,v in ev if k=='G']      # by = 도장 증명으로 확인한 것인가, spare = 도장의 전제가 남긴 가장 작은 여유(초). 0 보다 작으면 어긋난 것이라 도장을 쓰지 않는다
        s.most=[]; s.real=[]      # 시계마다: 바로 앞 시계부터 여기까지 들어갈 수 있는 프레임 수의 최대(모르면 None), 그 시계 줄에 찍힌 실제 시각의 (처음, 마지막)
        lo,hi,last,wait=[],[],None,[]
        for k,v in ev:
            if k=='N':
                hi+=[v-x for x in wait]; wait=[]; last=v
            elif k=='T':
                if last is not None: lo.append(last-v)
                wait.append(v)
        s.t=[]; s.one=[]; s.dur=dur; s.off=None; s.err=None; n=[v for k,v in ev if k=='F']
        if any(b<a for a,b in zip(n,n[1:])): s.err='프레임 번호가 되돌아감'; return      # 이러면 g-f=1 을 믿을 수 없다
        if not lo or not hi: s.err='시계 줄이 없음'; return
        # 시계는 되돌아가지 않으므로 「앞 시계 ≤ T+off ≤ 뒤 시계」. 두 끝이 만나는 곳이 off 다. 두 끝이 반올림보다 더 어긋나거나 벌어지면(같은 프레임이 둘로 갈릴 수 있음) 시계를 믿지 않는다
        a,b=max(lo),min(hi); s.off=(a+b)/2
        if abs(a-b)>2*EPS: s.err=f'경기 시작 시각을 못 맞춤({a-b:+.4f})'; return
        P=[]      # [경기 시각, 시계 줄에서 온 값인가, 이 시계를 마지막으로 본 때까지의 가장 큰 번호(그 프레임의 번호 이하)]
        top=None; low=[]
        for k,v in ev:
            if k=='F':
                top=v if top is None else max(top,v)
                low.append((len(P),v)); continue
            if k=='G': continue
            if k=='R':
                if P: P[-1][3]=min(P[-1][3],v); P[-1][4]=max(P[-1][4],v)
                continue
            x=v-s.off if k=='N' else v
            if P and x<=P[-1][0]+EPS:      # 같은 프레임의 다른 줄
                if k=='N' and not P[-1][1]: P[-1][0]=max(x,P[-2][0] if len(P)>1 else x); P[-1][1]=True      # 반올림 안 된 값으로 바꾼다
                P[-1][2]=top; continue
            P.append([x,k=='N',top,1e9,-1e9,top])      # 마지막 = 이 시계가 처음 나온 때까지의 가장 큰 번호
        # low = 번호와 그것을 볼 때까지 나온 시계 수
        nxt=[None]*(len(P)+1); m=None; j=len(low)-1
        for i in range(len(P),0,-1):      # 시계 i-1 이 처음 나온 뒤에 본 가장 작은 번호(그 프레임의 번호 이상)
            while j>=0 and low[j][0]>=i: m=low[j][1] if m is None else min(m,low[j][1]); j-=1
            nxt[i-1]=m
        # 시계가 바뀌면 프레임도 바뀐 것이라 번호가 적어도 1 커진다. 그래서 번호를 못 본 시계도 앞뒤의 번호와 시계 수로 번호의 범위(L ~ U)가 정해진다
        L=[p[2] for p in P]; U=nxt[:len(P)]
        for i in range(1,len(P)):
            if L[i-1] is not None: L[i]=L[i-1]+1 if L[i] is None else max(L[i],L[i-1]+1)
        for i in range(len(P)-2,-1,-1):
            if U[i+1] is not None: U[i]=U[i+1]-1 if U[i] is None else min(U[i],U[i+1]-1)
        num=[bool(i) and P[i-1][2] is not None and nxt[i] is not None and nxt[i]-P[i-1][2]==1 for i in range(len(P))]      # 번호만으로 확인된 것
        ok=bool(scale) and s.stamp(P,L,U,G,scale)
        for i,p in enumerate(P):
            if p[0]<-EPS or p[0]>dur+.002: continue
            s.most.append(U[i]-L[i-1] if i and U[i] is not None and L[i-1] is not None else None); s.real.append((p[3],p[4])); s.t.append(p[0]); s.one.append(bool(s.t[1:]) and (num[i] or ok and s.most[-1]==1)); s.by.append(s.one[-1] and not num[i])
    def stamp(s,P,L,U,G,scale):
        """도장 증명(머리말). 전제가 이 경기의 모든 자리에서 맞으면 번호의 두 한계 L · U 를 좁히고 True. 하나라도 어긋나거나 볼 자리가 없으면 그대로 두고 False"""
        tm=[g[1] for g in G]; no=[g[0] for g in G]; first=[]; last=-1e9; j=0; hi=1e9; lo=-1e9
        if tm!=sorted(tm) or no!=sorted(no): return False      # 도장이나 번호가 되돌아감(자정을 넘긴 경기도 여기서 빠진다)
        # 기준 O = 「경기 시각 0 의 실제 시각」. 프레임의 시작 = O + 시계/배속. 그 시계가 처음 찍힌 도장보다 늦을 수 없고(위 한계 hi), 앞 프레임에서 찍힌 마지막 도장보다 이를 수 없다(아래 한계 lo)
        for i,p in enumerate(P):
            low=p[5]      # 시계 i 의 「첫」 프레임 번호의 아래 한계. 경기가 끝나면 시계가 멈춘 채 번호만 늘어나므로, 그 시계에서 본 번호(p[2])가 아니라 처음 나온 때까지의 번호를 쓴다
            if i and L[i-1] is not None: low=max(L[i-1]+1,low or 0)
            first.append(low)
            while j<len(G) and low is not None and no[j]<low: last=max(last,tm[j]); j+=1      # 앞 프레임인 것이 확실한 번호 줄
            if last>0: lo=max(lo,last-p[0]/scale)
            if p[3]<1e8: hi=min(hi,p[3]-p[0]/scale)
            last=max(last,p[4])
        if hi>1e8 or lo<-1e8: return False
        s.spare=hi-lo+TRUNC
        if s.spare<0: return False      # 어느 자리에선가 게임 시간이 실제 시간 × 배속과 다르게 흘렀다
        A,B=list(L),list(U)
        for i,p in enumerate(P):
            a=bisect.bisect_left(tm,lo+p[0]/scale-STEP); b=bisect.bisect_right(tm,hi+p[0]/scale+STEP)
            if a: A[i]=max(A[i] or 0,no[a-1]+1)      # 이 프레임이 시작하기 전에 찍힌 번호보다는 크다
            if b<len(G): B[i]=no[b] if B[i] is None else min(B[i],no[b])      # 이 프레임이 시작한 뒤에 찍힌 번호보다는 크지 않다
            if B[i] is not None and max(first[i] or 0,no[a-1]+1 if a else 0)>B[i]: s.spare=-1.; return False      # 이미 아는 번호와 모순
        for i in range(1,len(P)):
            if A[i-1] is not None: A[i]=A[i-1]+1 if A[i] is None else max(A[i],A[i-1]+1)
        for i in range(len(P)-2,-1,-1):
            if B[i+1] is not None: B[i]=B[i+1]-1 if B[i] is None else min(B[i],B[i+1]-1)
        L[:]=A; U[:]=B; return True
    def at(s,T,tol=.0025):
        """경기 시각 T 에 끝난 프레임의 확인된 길이. 확인 못 하면 0"""
        i=bisect.bisect_left(s.t,T-tol); return s.t[i]-s.t[i-1] if 0<i<len(s.t) and s.t[i]<=T+tol and s.one[i] else 0.
    def gap(s,T,tol=.0025):
        """경기 시각 T 에 끝난 「프레임 하나로 확인 안 된 틈」: (바로 앞 시계, 길이, 들어갈 수 있는 프레임 수의 최대, 앞 시계의 프레임이 적어도 이만큼은 실제로 돌았다는 초). 그런 틈이 아니면 None"""
        i=bisect.bisect_left(s.t,T-tol)
        if not(0<i<len(s.t) and s.t[i]<=T+tol) or s.one[i] or s.most[i] is None: return None
        a,b=s.real[i-1]; return s.t[i-1],s.t[i]-s.t[i-1],s.most[i],max(0.,b-a-.001)      # 도장은 1/1000초 단위라 그만큼 뺀다
    def within(s,a,b):
        """[a, b] 와 겹치는 확인된 프레임들의 길이, 긴 것부터"""
        i=max(1,bisect.bisect_left(s.t,a)); o=[]
        while i<len(s.t) and s.t[i-1]<b:
            if s.one[i]: o.append(s.t[i]-s.t[i-1])
            i+=1
        return sorted(o,reverse=True)
    def stat(s):
        """요약: 긴 프레임 수(0.334 · 0.7 · 1초 초과), 차지한 시간, 최대, 확인 안 된 시간과 그 토막 수, 경기 시간"""
        if s.err or not s.t: return dict(n334=0,n700=0,n1000=0,sec=0.,max=0.,unk=s.dur,unkn=1,dur=s.dur)
        g=[(b-a,o) for a,b,o in zip(s.t,s.t[1:],s.one[1:])]; L=[x for x,o in g if o and x>LONG]; U=[x for x,o in g if not o and x>LONG]+[x for x in(s.t[0],s.dur-s.t[-1]) if x>LONG]
        return dict(n334=len(L),n700=sum(x>.7 for x in L),n1000=sum(x>1 for x in L),sec=sum(L),max=max(L,default=0.),unk=sum(U),unkn=len(U),dur=s.dur)
NONE=Frames([],0.)      # 전체 로그가 없을 때: 아무것도 설명해 주지 않는다
def read(path,durs,scale=None):
    """전체 로그 → {경기 이름: Frames}. durs = {경기 이름: 경기 시간}, scale = 배속"""
    E={}; cur=None
    for l in gzip.open(path,'rt',errors='replace'):
        if LINE.match(l):
            m=MATCH.search(l)
            if m: cur=E.setdefault(m[1],[])
            if cur is not None and m and FINE.match(l):
                t=TIME.search(l)
                if t: cur.append(('T',float(t[1])))
        elif cur is not None and ('Now=' in l or 'rame=' in l):
            # [2026-12-30 고침] UAS-PC-RECOVERY 줄의 frame= 은 찍는 때의 번호가 아니라 모아 두었다 나중에 적는 옛 번호다(UnitView.EmitSample 의 s.Frame). 번호로 쓰면 안 된다
            f=None if '[UAS-PC-RECOVERY]' in l else NUM.search(l); n=CLOCK.search(l)
            if n and float(n[1])==0: n=None      # 0 = 플레이를 끝내는 정리 때의 값(번호 0 과 같은 까닭)
            if n: cur.append(('N',float(n[1])))
            r=STAMP.match(l); r=3600*int(r[1])+60*int(r[2])+float(r[3]) if r else None
            if f and f[1]!='0': cur.append(('F',int(f[1])))      # 0 = 플레이를 끝내는 정리 때의 값(프레임이 아님)
            if f and f[1]!='0' and r is not None and '[UAS-SOLO-PURSUIT]' in l: cur.append(('G',(int(f[1]),r)))      # 이 줄은 찍는 그 순간의 Time.frameCount 를 적는다(UnitView.MovementAuthority.cs 에서 확인). 확인한 줄만 쓴다
            if n and f: cur.append(('N',float(n[1])))      # 한 줄에 둘 다 있으면 같은 프레임이다: 번호를 시계로 감싼다
            if n and r is not None: cur.append(('R',r))
    return {k:Frames(E.get(k,[]),d,scale) for k,d in durs.items()}
def text(k,f):
    x=f.stat(); return f"[긴 프레임] {k} 경기 {x['dur']:.1f}초 · 0.334초 넘음 {x['n334']} · 0.7초 넘음 {x['n700']} · 1초 넘음 {x['n1000']} · 그 시간 {x['sec']:.3f}초 · 최대 {x['max']:.4f} · 확인 안 된 긴 틈 {x['unkn']}곳 {x['unk']:.3f}초"+(f' · 못 잼: {f.err}' if f.err else '')
def proofs(k,f):
    """도장 증명으로 확인한 긴 프레임을 하나씩 이름을 적어 남긴다. 전제가 어긋나 도장을 못 쓴 경기도 적는다"""
    o=[f"[도장 증명] {k} {a:.4f} → {b:.4f} 틈 {b-a:.4f} = 프레임 하나(번호의 한계 차이 1 · 이 경기에서 도장 전제가 어긋나기까지 남은 여유 {f.spare:.4f}초)" for a,b,y in zip(f.t,f.t[1:],f.by[1:]) if y and b-a>LONG]
    return o+([f"[도장 증명] {k} 안 씀: 전제가 어긋남({f.spare:.4f}초)"] if f.spare is not None and f.spare<0 else [])
def total(root):
    """팔마다 합: 묶음의 arm/*.check.txt 에 남긴 [긴 프레임] 줄만 읽는다(전체 로그가 없어도 된다)"""
    import glob,os
    o={}
    for p in sorted(glob.glob(root+'/arm/*.check.txt')):
        for l in open(p):
            if l.startswith('[긴 프레임] '):
                v=[float(x) for x in re.findall(r'(?:경기|넘음|시간|최대|틈|곳) (\d+\.?\d*)',l)]; assert len(v)==8,l; o.setdefault(os.path.basename(p).split('-')[0],[]).append(v)
    for a,V in sorted(o.items()):
        S=[sum(x) for x in zip(*V)]; print(f"{a}: {len(V)}판 {S[0]:.0f}초 · 0.334초 넘음 {S[1]:.0f}(판당 {S[1]/len(V):.2f}) · 0.7초 넘음 {S[2]:.0f} · 1초 넘음 {S[3]:.0f} · 그 시간 {S[4]:.2f}초 = 경기 시간의 {100*S[4]/S[0]:.3f}% · 최대 {max(x[5] for x in V):.4f} · 잴 수 있던 시간 {100*(1-S[7]/S[0]):.1f}%(그 안에서는 {100*S[4]/(S[0]-S[7]):.3f}%) · 확인 안 된 긴 틈 {S[6]:.0f}곳")
if __name__=='__main__':
    if sys.argv[1]=='sum': total(sys.argv[2]); sys.exit()
    for k,f in read(sys.argv[1],{m['matchKey']:m['durationGameSec'] for m in map(json.loads,open(sys.argv[2],encoding='utf-8-sig'))}).items(): print(text(k,f),'· 시계',len(f.t),'하나로 확인',sum(f.one),'확인된 것 가운데 최대',round(max([b-a for a,b,o in zip(f.t,f.t[1:],f.one[1:]) if o],default=0),4))
