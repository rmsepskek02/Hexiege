# 고정 소스(지난 시험의 src-tower) 위에 「타워 체력 2배 + 종족별 타워 잡는 유닛」을 잇는다(한 번만). 새 파일 둘(TowerSiegeTrial.cs · BalancingSiegeLog.cs)은 따로 있고, 여기서는 기존 파일의 이음새만 고친다.
#   python3 -I apply_siege.py <src-siege 폴더>
# 고칠 자리의 글자가 정확히 한 번 나오지 않으면 멈춘다. 두 번 돌리면 첫 자리부터 멈추므로 겹쳐 고쳐지지 않는다.
import os,sys
V=os.path.abspath(sys.argv[1])+'/Assets/_Project/'
def sub(f,*prs):
    t=open(V+f,newline='').read(); assert '\r\n' not in t,f
    for a,b in prs: assert t.count(a)==1,(f,t.count(a),a[:90]); t=t.replace(a,b)
    open(V+f,'w',newline='').write(t)
# 1. 타워 체력: 설정 파일을 읽어 넣는 자리
sub('Scripts/Bootstrap/GameBootstrapper.Setup.cs',*((f'MaxHp = entry.{r}MaxHp,\n',f'MaxHp = Hexiege.Application.Services.TowerSiegeTrial.MaxHp(entry.buildingType, entry.{r}MaxHp), // -towerSiege on 이면 방어 타워만 2배\n') for r in('human','spirit','transcendence')))
# 2 · 3. 전차와 곰이 타워에 주는 피해: 원래의 건물 2배 바로 뒤
A='Scripts/Application/'
sub(A+'UseCases/UnitCombatUseCase.cs',
('                damage *= 2;\n            }\n\n            // ② 대상','''                damage *= 2;
            }

            // [측정용 -towerSiege on] 방어 타워를 때리는 전차는 한 번 더 2배(합 4배), 곰은 3배. 꺼져 있거나 해당이 없으면 받은 값 그대로다.
            damage = Hexiege.Application.Services.TowerSiegeTrial.DamageToTower(attacker.Type, target, damage);

            // ② 대상'''),
('            RetNoteDamage(attacker, target, hpBefore, ResolveVictimWriter(presentationWave)); // [반격] 맞았다는 표시만 한다\n','''            if (target is BuildingData hitBuilding) Hexiege.Application.Services.TowerSiegeTrial.BuildingHit?.Invoke(attacker, hitBuilding, rawDamage, finalDamage, hpBefore); // [기록용] 세기만 한다
            RetNoteDamage(attacker, target, hpBefore, ResolveVictimWriter(presentationWave)); // [반격] 맞았다는 표시만 한다
'''),
('            IncomingDamage.Apply(_supportEffects, target, ComputeFinalDamage(attacker, target, amount), amount, IncomingDamageWriter.Splash);\n','''            int finalAmount = ComputeFinalDamage(attacker, target, amount);
            IncomingDamage.Apply(_supportEffects, target, finalAmount, amount, IncomingDamageWriter.Splash);
            if (target is BuildingData hitBuilding) Hexiege.Application.Services.TowerSiegeTrial.BuildingHit?.Invoke(attacker, hitBuilding, amount, finalAmount, hpBefore); // [기록용] 세기만 한다
'''),
('            RetNoteDamage(null, target, retHpBefore, IncomingDamageWriter.Skill);','''            if (target is BuildingData hitBuilding) Hexiege.Application.Services.TowerSiegeTrial.BuildingHit?.Invoke(null, hitBuilding, rawDamage, finalDamage, retHpBefore); // [기록용] 세기만 한다
            RetNoteDamage(null, target, retHpBefore, IncomingDamageWriter.Skill);'''))
# 4. 곰이 타워에게 받는 피해: 방어 연구 감쇄 → 대지의 갑주 → 여기 → 보호막 → 체력
sub(A+'Combat/IncomingDamage.cs',
('                int hpDamage = effects.AbsorbShield(unit, finalDamage, writer);\n','''                // [측정용 -towerSiege on] 방어 타워가 곰에게 준 피해는 절반. 꺼져 있거나 해당이 없으면 finalDamage 그대로다. 진단에는 종전처럼 finalDamage 를 넘긴다.
                int towerScaled = Services.TowerSiegeTrial.DamageFromTower(unit, finalDamage, writer);
                int hpDamage = effects.AbsorbShield(unit, towerScaled, writer);
'''),
('''「건물 · 서비스 없음 — 기존과 같은 값 그대로(대지의 갑주는 유닛만 — Plan S-4 표 아래).」
''','''「건물 · 서비스 없음 — 기존과 같은 값 그대로(대지의 갑주는 유닛만 — Plan S-4 표 아래).」
            if (target is UnitData plainUnit) damage = Services.TowerSiegeTrial.DamageFromTower(plainUnit, damage, writer); // [측정용] 위와 같은 규칙
'''))
# 하네스: 스위치 검사와 기록기
E='Tests/Editor/'
sub(E+'BalancingHarness.cs',
('            HomeTowerTrial.Enabled = homeTower;\n','''            // 타워 체력 2배 + 종족별 타워 잡는 유닛(-towerSiege on|off). 인자가 없으면 off. AI 행동이 아니라 피해 규칙이라 함께 켜야 할 것은 없다.
            if (!HomeDefenseTrial.TryRead(trialArgs, TowerSiegeTrial.ArgName, out bool towerSiege, out string towerSiegeError))
            {
                Debug.LogError("[Balancing] " + towerSiegeError);
                EditorApplication.Exit(2);
                return;
            }
            TowerSiegeTrial.Enabled = towerSiege;
            HomeTowerTrial.Enabled = homeTower;
'''),
('        private static BalancingHomeDefLog s_homeLog;\n','        private static BalancingHomeDefLog s_homeLog;\n        private static BalancingSiegeLog s_siegeLog; // [SIEGE] 타워와 타워 잡는 유닛의 기록\n'),
('                s_homeLog = new BalancingHomeDefLog(() => s_collector.ElapsedGameSec());\n','                s_homeLog = new BalancingHomeDefLog(() => s_collector.ElapsedGameSec());\n                s_siegeLog = new BalancingSiegeLog(() => s_collector.ElapsedGameSec()); // s_homeLog 뒤에 만들어야 한다(타워 명중 알림을 이어 듣는다)\n'),
('            s_homeLog?.Begin(record.MatchKey); // [HOMEDEF] 기록(켰을 때만)\n','            s_homeLog?.Begin(record.MatchKey); // [HOMEDEF] 기록(켰을 때만)\n            s_siegeLog?.Begin(record.MatchKey); // [SIEGE] 기록(켰을 때만)\n'),
('                s_homeLog?.End(homeOwner.','                s_siegeLog?.End();\n                s_homeLog?.End(homeOwner.'))
sub(E+'BalancingFrameLog.cs',('HomeMaxTowers={HomeTowerTrial.MaxTowers} ','HomeMaxTowers={HomeTowerTrial.MaxTowers} TowerSiege={(TowerSiegeTrial.Enabled ? "on" : "off")} '))
