# check2 의 소스 위에 「묶음을 정말 모은다」 고침을 얹는다(한 번만). 고치기 전 파일은 old-check2/ 에 있다.
import os
V=os.path.dirname(os.path.abspath(__file__))+'/../'; A='src-value/Assets/_Project/Scripts/Application/Services/AIOpponentController.'
def sub(f,*prs):
    t=open(V+f).read()
    for a,b in prs: assert t.count(a)==1,(f,t.count(a),a[:90]); t=t.replace(a,b)
    open(V+f,'w').write(t); print(f,len(prs))
sub(A+'HomeDefense.cs',
('''//        묶음 값이 모임(Gold) · 45초 버팀(Time45) · 타워 부서짐(TowerLost) · 성 2칸 안에 적인데 타워 없음(CastleNear)
//        · 성 체력 10% 잃음(CastleHp) · 8칸 안에 적이 10초 없음(Clear) · 수입 0(NoIncome)
//        · 상대 3단계 유닛(Enemy3) · 생산 건물 0(NoBarracks) · 타워를 25초 안에 못 지음(Tower25) · 지을 자리 없음(NoTile)
// 묶음   생산 건물마다 「만드는 것 1 + 대기 1」, 곧 2기까지 채운다.
''','''//        다 모음   모든 생산 건물의 줄이 비었고 골드가 「건물마다 다음 2기」 값 이상(Gold)
//        급함      타워가 부서져 하나도 안 남음(TowerLost) · 성 2칸 안에 적인데 타워 없음(CastleNear, 버티기에서만) · 성 체력 10% 잃음(CastleHp)
//                  → 급해도 「건물마다 1기」를 넣을 돈과 칸이 될 때까지는 더 모은다. 한 기도 못 넣고 푸는 일을 없애려는 것이다
//        바로      45초 버팀(Time45) · 수입 0(NoIncome) · 상대 3단계 유닛(Enemy3) · 생산 건물 0(NoBarracks)
//                  · 8칸 안에 적이 10초 없음(Clear) · 타워를 25초 안에 못 지음(Tower25) · 지을 자리 없음(NoTile)
// 묶음   생산 건물마다 「만드는 것 1 + 대기 1」, 곧 2기까지 채운다. 다 모으기 전에 풀면 있는 돈과 빈 칸만큼 넣는다.
'''),
('''        /// <summary>묶음에 넣을 자리가 있는 생산 건물 하나.</summary>
''','''        /// <summary>묶음의 값과 자리. 푸는 조건과 기록이 같은 수를 쓰도록 한꺼번에 센다.</summary>
        private struct HomeBundle
        {
            public int Lines;      // 뽑을 순서가 정해진 살아 있는 생산 건물 수
            public int EmptyLines; // 그중 만드는 것도 기다리는 것도 없는 건물 수
            public int OpenLines;  // 그중 1기라도 더 넣을 칸이 있는 건물 수(2기가 안 찬 건물)
            public int Full;       // 건물마다 다음 2기의 값의 합. 지금 줄에 무엇이 있든 똑같이 센다
            public int Min;        // 건물마다 다음 1기의 값의 합. 급할 때의 최소 묶음
        }

        /// <summary>뽑을 순서가 정해진 생산 건물 하나.</summary>
'''),
('''        private int _homeTowers;          // 지난번 살펴볼 때의 성 6칸 타워 수. 줄었으면 부서진 것이다
''','''        private int _homeTowers;          // 지난번 살펴볼 때의 성 6칸 타워 수. 줄었으면 부서진 것이다
        private bool _homeTowerFell;      // 켠 뒤 타워가 하나라도 부서졌는가
'''),
('''        private string _homeSkip;
''','''        private string _homeSkip;
        private string _homeWait;         // 급한데 최소 묶음이 안 돼 기다리기 시작한 까닭
'''),
('''            _homeClearTimer = view.NearEnemies > 0 ? 0f : _homeClearTimer + elapsed;
''','''            _homeClearTimer = view.NearEnemies > 0 ? 0f : _homeClearTimer + elapsed;
            if (view.Towers < _homeTowers) _homeTowerFell = true;
'''),
('''            _homeTowers = view.Towers;
            _homeCastleHp''','''            _homeTowers = view.Towers;
            _homeTowerFell = false;
            _homeWait = null;
            _homeCastleHp'''),
('''        /// 나머지 위험은 지은 뒤에 본다. 적이 성에 붙었어도 돈이 있으면 타워가 먼저이기 때문이다.
''','''        /// 나머지는 지어 본 뒤에 본다. 적이 성에 붙었어도(CastleNear) 타워가 먼저이므로 그 조건은 여기서 아예 보지 않는다.
'''),
('Value={BundleValue(FindOpenLines(), out _)}");','Full={MeasureBundle().Full}");'),
('''            // 빈 칸이 하나도 없으면 살 것이 없다. 이때 묶음 값은 0이지만 「다 모았다」로 보지 않고 칸이 빌 때까지 더 모은다.
            int value = BundleValue(FindOpenLines(), out int want);
            if (want > 0 && _resource.GetGold(AiTeam) >= value) return "Gold";
''','''            // 줄이 모두 비어야 건물마다 2기를 한꺼번에 넣을 수 있다. 한 칸이 비었다고 1기씩 사면 모으는 뜻이 없다.
            HomeBundle bundle = MeasureBundle();
            if (bundle.Lines > 0 && bundle.EmptyLines == bundle.Lines && _resource.GetGold(AiTeam) >= bundle.Full) return "Gold";
            if (view.DangerEnemies > 0 && view.Towers < 1 && MinBundleReady("CastleNear")) return "CastleNear";
'''),
('''            return view.Towers < _homeTowers ? "TowerLost" : null;
''','''            return _homeTowerFell && view.Towers < 1 && MinBundleReady("TowerLost") ? "TowerLost" : null;
'''),
('''        /// <summary>성이 위험한가, 적이 물러갔는가, 모을 수입이 있는가. 타워 상태와 버티기 상태에서 같이 쓴다.</summary>
''','''        /// <summary>
        /// 급해서 풀고 싶을 때, 「건물마다 1기」를 정말 넣을 수 있는가. 아니면 풀지 않고 더 모은다.
        /// 돈만 보지 않고 칸도 본다. 줄이 꽉 찬 건물이 있으면 돈이 있어도 그 건물에는 1기도 못 넣기 때문이다.
        /// </summary>
        /// <param name="reason">풀고 싶은 까닭(기록용).</param>
        private bool MinBundleReady(string reason)
        {
            HomeBundle bundle = MeasureBundle();
            if (bundle.Lines > 0 && bundle.OpenLines == bundle.Lines && _resource.GetGold(AiTeam) >= bundle.Min) return true;
            if (_homeWait != reason)
            {
                _homeWait = reason;
                HomeLog("Wait", $" Reason={reason} Gold={_resource.GetGold(AiTeam)} Min={bundle.Min} Lines={bundle.Lines} OpenLines={bundle.OpenLines}");
            }
            return false;
        }

        /// <summary>성 체력을 많이 잃었는가, 모을 수입이 있는가, 적이 물러갔는가. 타워 상태와 버티기 상태에서 같이 쓴다.</summary>
'''),
('''            if (view.DangerEnemies > 0 && view.Towers < 1) return "CastleNear";
            if (_homeCastleHp - castle.Hp >= castle.MaxHp * HomeCastleLossRatio) return''','''            if (_homeCastleHp - castle.Hp >= castle.MaxHp * HomeCastleLossRatio && MinBundleReady("CastleHp")) return'''),
('''            HomeState from = _homeState;
''','''            HomeState from = _homeState;
            HomeBundle bundle = MeasureBundle();
'''),
('$"Value={value} Want={want} Put={put} Spent={spent} Barracks={view.Barracks} OpenLines={lines.Count} " +','$"Full={bundle.Full} Min={bundle.Min} Value={value} Want={want} Put={put} Spent={spent} Barracks={view.Barracks} " +\n                $"Lines={bundle.Lines} EmptyLines={bundle.EmptyLines} OpenLines={bundle.OpenLines} Wait={_homeWait ?? "-"} " +'),
('''        /// <summary>
        /// 아직 2기가 안 찬 생산 건물을 모은다.''','''        /// <summary>모든 생산 건물을 놓고 묶음의 값과 자리를 센다.</summary>
        private HomeBundle MeasureBundle()
        {
            var bundle = new HomeBundle();
            foreach (HomeLine line in FindLines())
            {
                bundle.Lines++;
                if (line.Queued == 0) bundle.EmptyLines++;
                if (line.Queued < HomeOrdersPerBarracks) bundle.OpenLines++;
                bundle.Min += UnitProductionStats.GetGoldCost(line.Pattern.Peek());
                for (int i = 0; i < HomeOrdersPerBarracks; i++) bundle.Full += UnitProductionStats.GetGoldCost(line.Pattern.PeekAt(i));
            }
            return bundle;
        }

        /// <summary>
        /// 아직 2기가 안 찬 생산 건물을 모은다.'''),
('''        private List<HomeLine> FindOpenLines()
        {
''','''        private List<HomeLine> FindOpenLines()
        {
            List<HomeLine> open = FindLines();
            open.RemoveAll(line => line.Queued >= HomeOrdersPerBarracks);
            open.Sort((a, b) => a.Turn != b.Turn ? a.Turn.CompareTo(b.Turn) : a.BarracksId.CompareTo(b.BarracksId));
            return open;
        }

        /// <summary>뽑을 순서가 정해진 살아 있는 생산 건물을 모두 모은다.</summary>
        private List<HomeLine> FindLines()
        {
'''),
('''                if (queued >= HomeOrdersPerBarracks) continue;
''',''),
('''            }
            open.Sort((a, b) => a.Turn != b.Turn ? a.Turn.CompareTo(b.Turn) : a.BarracksId.CompareTo(b.BarracksId));
            return open;
        }

        /// <summary>묶음 값 = 빈 칸만큼, 각 건물의 순서에서 다음에 나올 유닛 값의 합.</summary>''','''            }
            return open;
        }

        /// <summary>[기록용] 지금 빈 칸만큼의 값 = 각 건물의 순서에서 다음에 나올 유닛 값의 합.</summary>'''))
sub(A+'EmptySpot.cs',
('4칸 안에 상대 전투 유닛이 있으면 후보가 아니다.','2칸 안에 상대 전투 유닛이 있거나, 원래 랠리와 같은 칸이면 후보가 아니다.'),
('EmptySpotClearRadius = 4;','EmptySpotClearRadius = 2;'),
('''Units={units} Candidates={all}");
        }''','''Units={units} Origin={(origin.HasValue ? HomeTile(origin.Value).ToString() : "-")} Candidates={all}");
        }'''),
('            HexCoord? spot = FindEmptySpot(castle, out','            HexCoord? origin = EffectiveRally(); // 이 시점에는 빈 곳이 꺼져 있으므로 「원래 랠리」다\n            HexCoord? spot = FindEmptySpot(castle, origin, out'),
('Batch={_homeBatch} Candidates={all}"); return; }','Batch={_homeBatch} Origin={(origin.HasValue ? HomeTile(origin.Value).ToString() : "-")} Candidates={all}"); return; }'),
('''        /// <param name="isEnemyPost">''','''        /// <param name="origin">원래 랠리. 같은 칸을 고르면 바뀌는 것이 없으므로 뺀다.</param>
        /// <param name="isEnemyPost">'''),
('FindEmptySpot(HexCoord castle, out bool','FindEmptySpot(HexCoord castle, HexCoord? origin, out bool'),
('if (distance <= EmptySpotClearRadius) continue;','if (distance <= EmptySpotClearRadius || (origin.HasValue && origin.Value == mine)) continue;'))
sub('check_run_value.py',
("put[d['Batch']]=d['Put']; st=None","if r in('CastleNear','CastleHp','TowerLost') and (a<d['Min'] or d['OpenLines']!=d['Lines'] or d['Put']<d['Lines']): o.append(f'{w} 급한 풀기인데 최소 묶음이 아님 {r}')\n                put[d['Batch']]=d['Put']; st=None"),
("Gold=a>=d['Value'] and d['Want']>0 and st=='Hold'","Gold=a>=d['Full'] and d['EmptyLines']==d['Lines']>0 and d['Put']==2*d['Lines'] and st=='Hold'"),
("CastleNear=d['Danger']>=1 and d['Towers']==0,","CastleNear=st=='Hold' and d['Danger']>=1 and d['Towers']==0,"),
("TowerLost=True,","TowerLost=d['Towers']==0,"),
("d['Away']<=4","d['Away']<=2 or d['Origin']==d['Tile']"),
("Value=2.*p,Want=2.","Value=2.*p,Full=2.*p,Min=1.*p,Lines=1.,EmptyLines=1.,Want=2."),
("Wrong=0.,Away=9.","Wrong=0.,Origin=12.,Away=9."),
("ch(10,Away=4.)","ch(10,Away=2.),ch(10,Origin=30.),ch(9,EmptyLines=0.),ch(9,Full=999.),ch(9,Reason='TowerLost',Towers=1.),ch(9,Reason='CastleHp',CastleLoss=2400.,Min=999.),ch(9,Reason='CastleHp',CastleLoss=2400.,OpenLines=0.)"),
("dict(Reason='TowerLost'))","dict(Reason='TowerLost',Towers=0.))"))
sub('valuescore.py',
("else: sys.exit('score","elif c=='bundle': sys.exit(not bundle(read(r)))\n    else: sys.exit('score"),
("def spots(A,out=print):",'''def bundle(A,out=print):
    """고친 뒤의 점검 통과선(첫 경기 전에 고정). 0 ~ 1기 비율은 수입 0 · 생산 건물 0 으로 푼 것을 뺀다"""
    H=[x for g in A.values() for r in g.values() for x in r['H']]; rel=[d for k,d in H if k=='Release']; v=[d['Put'] for d in rel]; s=[d['Put']<=1 for d in rel if d['Reason'] not in('NoIncome','NoBarracks')]
    z=Counter(d['Reason'] for d in rel if d['Put']==0); bad={k:n for k,n in z.items() if k not in('NoIncome','NoBarracks','Enemy3','Time45')}; ok=[med(v)>=3,rate(s)<=25,not bad]
    out(f"묶음 크기 중앙 {f1(med(v))}(3 이상) {'통과' if ok[0] else '어김'} · 0 ~ 1기 풀기 {f1(rate(s),0)}% [{len(s)}](25 이하) {'통과' if ok[1] else '어김'} · 0기 풀기의 까닭 {dict(z)} {'통과' if ok[2] else '어김'}")
    a,b=sum(k=='Spot' for k,_ in H),sum(k=='SpotNone' for k,_ in H); out(f"빈 곳 고르기 {a}/{a+b}(절반 이상이면 충족, 아니어도 막지 않음) {'충족' if a+b and 2*a>=a+b else '못 미침'}"); return all(ok)
def spots(A,out=print):'''))
