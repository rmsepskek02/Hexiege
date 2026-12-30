# 고정 소스(지난 시험의 src-siege) 위에 「타워 체력 2100 + 타워 잡는 유닛 + 앞에서 맞아 주는 곰」을 잇는다(한 번만). 새 파일 둘(BearTankTrial.cs · BalancingBearLog.cs)은 따로 있고, 여기서는 기존 파일의 이음새만 고친다.
#   python3 -I apply_bear.py <src-bear 폴더>
# 고칠 자리의 글자가 정확히 정해 둔 횟수(보통 한 번)만큼 나오지 않으면 멈춘다. 두 번 돌리면 첫 자리부터 멈추므로 겹쳐 고쳐지지 않는다.
import os,sys
V=os.path.abspath(sys.argv[1])+'/Assets/_Project/'; T='Hexiege.Application.Services.'; todo={}
def sub(f,*prs):
    t=todo.get(f) or open(V+f,newline='').read(); assert '\r\n' not in t,f
    for a,b in prs: assert t.count(a)==1,(f,t.count(a),a[:90]); t=t.replace(a,b)
    todo[f]=t      # 모든 자리가 맞은 뒤에 한꺼번에 쓴다(반만 고쳐진 채 멈추지 않게)
A='Scripts/Application/'; E='Tests/Editor/'
# 1. 타워 체력: 설정 파일을 읽어 넣는 자리. 두 스위치는 함께 켤 수 없으므로 겹쳐 불러도 한쪽만 곱한다
sub('Scripts/Bootstrap/GameBootstrapper.Setup.cs',*((f'MaxHp = {T}TowerSiegeTrial.MaxHp(entry.buildingType, entry.{r}MaxHp), // -towerSiege on 이면 방어 타워만 2배\n',f'MaxHp = {T}BearTankTrial.MaxHp(entry.buildingType, {T}TowerSiegeTrial.MaxHp(entry.buildingType, entry.{r}MaxHp)), // -towerSiege on 또는 -bearTank on 이면 방어 타워만 2배\n') for r in('human','spirit','transcendence')))
# 2. 타워에 주는 피해: 원래의 건물 2배 뒤
sub(A+'UseCases/UnitCombatUseCase.cs',(f'            damage = {T}TowerSiegeTrial.DamageToTower(attacker.Type, target, damage);\n',f'''            damage = {T}TowerSiegeTrial.DamageToTower(attacker.Type, target, damage);
            // [측정용 -bearTank on] 방어 타워를 때리는 전차 4배(위의 건물 2배 포함) · 인페르노 2배 · 저격총병 2배 · 곰 3배. 꺼져 있거나 해당이 없으면 받은 값 그대로다.
            damage = {T}BearTankTrial.DamageToTower(attacker.Type, target, damage);
'''))
# 3. 타워의 표적. 후보를 거르는 조건(아군 · 죽음 · 사거리 · 정면 120도)은 건드리지 않고, 후보 가운데 가장 가까운 곰을 함께 기억해 두었다가 마지막에 고른다
sub(A+'UseCases/TowerCombatUseCase.cs',
('            UnitData closest = null;\n            float minDist = float.MaxValue;\n','''            UnitData closest = null;
            float minDist = float.MaxValue;
            // [측정용 -bearTank on] 후보 가운데 가장 가까운 곰. 꺼져 있으면 구해 두기만 하고 쓰지 않는다(PickTarget).
            UnitData closestBear = null;
            float minBearDist = float.MaxValue;
            Services.BearTankTrial.ScanBegin?.Invoke(tower); // [기록용] 세기만 한다
'''),
('                // 규칙 2/3: 사거리 안 + 현재까지 최단 거리면 타겟 후보로 갱신.\n','''                // [측정용] 여기까지 온 유닛이 사거리 안이면 「쏠 수 있는 적」이다. 기록기에 알리고, 곰이면 가장 가까운 곰을 갱신한다.
                if (dist <= maxWorldDist)
                {
                    Services.BearTankTrial.ScanNote?.Invoke(unit, dist);
                    if (unit.Type == UnitType.BearGuard && dist < minBearDist)
                    {
                        minBearDist = dist;
                        closestBear = unit;
                    }
                }

                // 규칙 2/3: 사거리 안 + 현재까지 최단 거리면 타겟 후보로 갱신.
'''),
('            return closest;\n        }\n','''            // [측정용 -bearTank on] 쏠 수 있는 곰이 있으면 가장 가까운 곰. 꺼져 있거나 곰이 없으면 closest 그대로다.
            return Services.BearTankTrial.PickTarget(closest, closestBear);
        }

        /// <summary>
        /// [측정용 — 기록 전용] 타워가 지금 쏠 수 있는 적 유닛(사거리 안, 인간 대포탑은 정면 범위 안)을 result 에 모은다.
        /// 위의 FindNearestEnemyUnit 과 같은 위치 · 거리 · 각도 계산을 쓴다. 그 메서드를 그대로 부르지 않는 까닭은
        /// 진단 집계([TOWER-ARC])와 표적 기록이 「실제로 쏘려고 고른 때」만 세야 하기 때문이다. 게임의 판정에는 쓰지 않는다.
        /// </summary>
        /// <param name="tower">볼 타워.</param>
        /// <param name="result">결과를 담을 목록. 먼저 비운다.</param>
        public void UnitsInRangeForRecord(BuildingData tower, List<UnitData> result)
        {
            result.Clear();
            if (_unitSpawn == null) return;
            RaceId race = ResolveRace(tower.Team);
            if (!TryResolveAttackRangeWorld(tower, race, out _, out float maxWorldDist)) return;
            Vector3 towerPos = _positionProvider != null ? _positionProvider.GetBuildingWorldPosition(tower.Id) : Vector3.zero;
            bool towerFromProvider = towerPos != Vector3.zero;
            if (!towerFromProvider) towerPos = _mapper.HexToWorld(tower.Position);
            bool frontArc = TowerFrontArc.AppliesTo(tower.Type, race);
            Vector3 towerDomainPos = frontArc && towerFromProvider ? _mapper.NormalizeToDomainPosition(towerPos) : towerPos;
            foreach (var unit in _unitSpawn.Units.Values)
            {
                if (unit.Team == tower.Team || !unit.IsAlive) continue;
                Vector3 unitPos = _positionProvider != null ? _positionProvider.GetUnitWorldPosition(unit.Id) : Vector3.zero;
                bool unitFromProvider = unitPos != Vector3.zero;
                if (!unitFromProvider) unitPos = _mapper.HexToWorld(unit.Position);
                if (Vector3.Distance(towerPos, unitPos) > maxWorldDist) continue;
                Vector3 unitDomainPos = frontArc && unitFromProvider ? _mapper.NormalizeToDomainPosition(unitPos) : unitPos;
                if (frontArc && !TowerFrontArc.IsInFrontArc(towerDomainPos, unitDomainPos, tower.Team, out _)) continue;
                result.Add(unit);
            }
        }
'''),
('                DiagArcNoteFire(building, target);\n\n','                DiagArcNoteFire(building, target);\n                Services.BearTankTrial.TowerFired?.Invoke(building, target); // [기록용] 세기만 한다\n\n'))
# 4. 곰이 받는 피해: 방어 연구 감쇄 → 대지의 갑주 → 여기(0.7, 타워면 0.5 더) → 보호막 → 체력
sub(A+'Combat/IncomingDamage.cs',
('                int towerScaled = Services.TowerSiegeTrial.DamageFromTower(unit, finalDamage, writer);\n','''                // [측정용 -bearTank on] 곰이 받는 모든 피해 0.7배, 방어 타워의 것은 거기에 0.5배 더. 꺼져 있거나 곰이 아니면 finalDamage 그대로다.
                int bearScaled = Services.BearTankTrial.DamageToBear(unit, finalDamage, writer);
                int towerScaled = Services.TowerSiegeTrial.DamageFromTower(unit, bearScaled, writer, finalDamage);
                int hpBeforeHit = unit.Hp;
'''),
('                target.TakeDamage(hpDamage);\n                // [진단 [SKILL-ARMOR]]','''                target.TakeDamage(hpDamage);
                if (unit.Type == UnitType.BearGuard) Services.BearTankTrial.BearDamaged?.Invoke(unit, writer, finalDamage, towerScaled, hpDamage, hpBeforeHit); // [기록용] 세기만 한다
                // [진단 [SKILL-ARMOR]]'''),
('            if (target is UnitData plainUnit) damage = Services.TowerSiegeTrial.DamageFromTower(plainUnit, damage, writer); // [측정용] 위와 같은 규칙\n            target.TakeDamage(damage);\n','''            if (target is UnitData plainUnit)
            {
                // [측정용] 위와 같은 규칙(효과 서비스가 없는 자리에서도 곰의 배수가 빠지지 않게).
                int before = damage, hpBeforeHit = plainUnit.Hp;
                damage = Services.TowerSiegeTrial.DamageFromTower(plainUnit, Services.BearTankTrial.DamageToBear(plainUnit, before, writer), writer, before);
                target.TakeDamage(damage);
                if (plainUnit.Type == UnitType.BearGuard) Services.BearTankTrial.BearDamaged?.Invoke(plainUnit, writer, before, damage, damage, hpBeforeHit); // [기록용]
                return damage;
            }
            target.TakeDamage(damage);
'''))
sub(A+'Services/TowerSiegeTrial.cs',
('        public static int DamageFromTower(UnitData target, int damage, IncomingDamageWriter writer)\n','''        /// <param name="before">기록에 「배수 전」으로 남길 값. 다른 스위치(-bearTank)가 먼저 곱했으면 그 전의 값이다. 계산에는 쓰지 않는다.</param>
        public static int DamageFromTower(UnitData target, int damage, IncomingDamageWriter writer, int before)
'''),
('            TowerDamage?.Invoke(target, shell, damage, result); // [기록용] 세기만 한다\n','            TowerDamage?.Invoke(target, shell, before, result); // [기록용] 세기만 한다\n'))
# 하네스: 스위치 검사와 기록기
sub(E+'BalancingHarness.cs',
('            TowerSiegeTrial.Enabled = towerSiege;\n','''            // 타워 체력 2100 + 타워 잡는 유닛 + 앞에서 맞아 주는 곰(-bearTank on|off). 인자가 없으면 off. 지난 시험의 -towerSiege 와 함께 켜면 같은 배수가 두 번 곱해지므로 막는다.
            if (!HomeDefenseTrial.TryRead(trialArgs, BearTankTrial.ArgName, out bool bearTank, out string bearTankError) || (bearTank && towerSiege))
            {
                Debug.LogError("[Balancing] " + (bearTankError ?? BearTankTrial.ArgName + " on 은 " + TowerSiegeTrial.ArgName + " on 과 함께 쓸 수 없다."));
                EditorApplication.Exit(2);
                return;
            }
            BearTankTrial.Enabled = bearTank;
            TowerSiegeTrial.Enabled = towerSiege;
'''),
('        private static BalancingSiegeLog s_siegeLog; // [SIEGE] 타워와 타워 잡는 유닛의 기록\n','        private static BalancingSiegeLog s_siegeLog; // [SIEGE] 타워와 타워 잡는 유닛의 기록\n        private static BalancingBearLog s_bearLog; // [BEAR] 타워의 표적과 곰이 받은 피해의 기록\n'),
('                s_siegeLog = new BalancingSiegeLog(() => s_collector.ElapsedGameSec()); // s_homeLog 뒤에 만들어야 한다(타워 명중 알림을 이어 듣는다)\n','                s_siegeLog = new BalancingSiegeLog(() => s_collector.ElapsedGameSec()); // s_homeLog 뒤에 만들어야 한다(타워 명중 알림을 이어 듣는다)\n                s_bearLog = new BalancingBearLog(() => s_collector.ElapsedGameSec()); // 위와 같은 까닭으로 맨 뒤\n'),
('            s_siegeLog?.Begin(record.MatchKey); // [SIEGE] 기록(켰을 때만)\n','            s_siegeLog?.Begin(record.MatchKey); // [SIEGE] 기록(켰을 때만)\n            s_bearLog?.Begin(record.MatchKey); // [BEAR] 기록(켰을 때만)\n'),
('                s_frameLog?.Tick(elapsed);\n','                s_frameLog?.Tick(elapsed);\n                s_bearLog?.Tick(elapsed); // 타워가 쏠 수 있는 곳에 있던 시간을 잰다\n'),
('            var homeOwner = UnityEngine.Object','            s_bearLog?.End();\n            var homeOwner = UnityEngine.Object'))
sub(E+'BalancingFrameLog.cs',('TowerSiege={(TowerSiegeTrial.Enabled ? "on" : "off")} ','TowerSiege={(TowerSiegeTrial.Enabled ? "on" : "off")} BearTank={(BearTankTrial.Enabled ? "on" : "off")} '))
for f,t in todo.items(): open(V+f,'w',newline='').write(t)
print('이은 파일',len(todo))
