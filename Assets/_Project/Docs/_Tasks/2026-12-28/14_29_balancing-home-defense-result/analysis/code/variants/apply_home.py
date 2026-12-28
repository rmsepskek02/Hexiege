# framerun 의 고정 소스 위에 「수비 타워」 시험의 고침을 얹는다(한 번만). 새 파일 셋은 따로 만들었다.
import os
R=os.path.dirname(os.path.abspath(__file__))+'/../src-home/Assets/_Project/'; A='Scripts/Application/Services/'; H='Tests/Editor/BalancingHarness.cs'
def sub(f,*prs):
    t=open(R+f,newline='').read(); nl='\r\n' if '\r\n' in t else '\n'
    for a,b in prs:
        a=a.replace('\n',nl); b=b.replace('\n',nl); assert t.count(a)==1,(f,t.count(a),a[:90]); t=t.replace(a,b)
    open(R+f,'w',newline='').write(t); print(f,len(prs))
sub(A+'AIOpponentController.cs',
('''            // [F] 부서진 생산 건물 복구가 새 단계보다 먼저다(규칙 38).
            if (_recoveryEnabled)
            {
                TickRecovery''','''            // [측정용] 「밀리면 타워를 짓는다」. 켜지면 다른 지출보다 먼저 돈을 모아야 하므로 맨 앞이다.
            if (_homeDefenseEnabled) TickHomeDefense(deltaTime);

            // [F] 부서진 생산 건물 복구가 새 단계보다 먼저다(규칙 38).
            if (_recoveryEnabled)
            {
                TickRecovery'''),
('''            // [F] 복구할 생산 건물이 남아 있으면 새 단계는 기다린다.
''','''            // [측정용] 수비 타워 값을 모으는 동안은 값이 드는 단계를 하지 않는다(전략이 짓던 타워 단계도 기다린다).
            if (HomeDefenseHoldsGold() && !IsFreeStep(step)) return;

            // [F] 복구할 생산 건물이 남아 있으면 새 단계는 기다린다.
'''),
('''            if (_unitProduction.EnqueueUnit(barracksId, line.Peek()))
            {
                NoteUnitEnqueued(line.Peek());''','''            // [측정용] 수비 타워 값을 모으는 동안은 첫 유닛을 넣지 않는다. 목록은 남으므로 TickProductionRetry 가 나중에 채운다.
            if (!HomeDefenseHoldsGold() && _unitProduction.EnqueueUnit(barracksId, line.Peek()))
            {
                NoteUnitEnqueued(line.Peek());'''),
('''            // [L] 차례가 아닌 라인은 넣지 않는다. 생산 완료 콜백''','''            // [측정용] 수비 타워 값을 모으는 동안은 유닛에 골드를 쓰지 않는다. 생산 완료 콜백 · 재시도 · R1 이 모두 여기서 멈춘다.
            if (HomeDefenseHoldsGold()) return false;

            // [L] 차례가 아닌 라인은 넣지 않는다. 생산 완료 콜백'''),
('''        private void ApplyRallyValue(int barracksId, HexCoord? rally)
        {
''','''        private void ApplyRallyValue(int barracksId, HexCoord? rally)
        {
            NoteRallyDuringHomeDefense(); // [측정용] 세기만 한다
'''))
sub(A+'AIOpponentController.Recovery.cs',('''            if (_unitTurnEnabled && UnitTurnActive()) return;

            LineState target''','''            if (_unitTurnEnabled && UnitTurnActive()) return;
            if (HomeDefenseHoldsGold()) return; // [측정용] 수비 타워 값을 모으는 동안은 재건도 기다린다

            LineState target'''))
sub(A+'AIOpponentController.Deferral.cs',('''            if (_unitTurnEnabled && UnitTurnActive()) return;
            if (HasUnfinishedLine())''','''            if (_unitTurnEnabled && UnitTurnActive()) return;
            if (HomeDefenseHoldsGold()) return; // [측정용] 수비 타워 값을 모으는 동안은 연구도 기다린다
            if (HasUnfinishedLine())'''))
sub(A+'AIOpponentController.UnitTurn.cs',('''            _unitTurn = false; // 번갈아''','''            _homeUnitFirst = false; // [측정용] 수비 타워 뒤의 유닛 1기를 넣었다
            _unitTurn = false; // 번갈아'''))
sub('Scripts/Application/UseCases/TowerCombatUseCase.cs',
('''            IncomingDamage.Apply(_supportEffects, target, damage, rawDamage, IncomingDamageWriter.Tower);
''','''            IncomingDamage.Apply(_supportEffects, target, damage, rawDamage, IncomingDamageWriter.Tower);
            Services.HomeDefenseTrial.TowerHit?.Invoke(tower, target, Mathf.Max(0, effectHpBefore - target.Hp)); // [측정용] 세기만 한다
'''),
('''            int applied = Math.Max(0, hpBefore - target.Hp);
''','''            int applied = Math.Max(0, hpBefore - target.Hp);
            Services.HomeDefenseTrial.TowerHit?.Invoke(tower, target, applied); // [측정용] 세기만 한다
'''))
sub('Tests/Editor/BalancingFrameLog.cs',('''                $"Costs={costs} Times={times}");''','''                $"HomeDef={(HomeDefenseTrial.Enabled ? "on" : "off")} Towers={TowerValues()} " +
                $"Costs={costs} Times={times}");'''),
('''        private void WriteProd(FrameTrial''','''        /// <summary>종족별 타워의 체력/피해/주기/사거리/값. 게임이 전투와 건설 때 읽는 바로 그 함수로 읽는다.</summary>
        private static string TowerValues()
        {
            var sb = new StringBuilder();
            foreach (RaceId race in new[] { RaceId.Human, RaceId.Spirit, RaceId.Transcendence })
                sb.Append(sb.Length > 0 ? "," : "").Append(race).Append(':')
                    .Append(BuildingStats.GetMaxHp(BuildingType.AutoTower, race)).Append('/')
                    .Append(BuildingStats.GetAttackPower(BuildingType.AutoTower, race)).Append('/')
                    .Append(N(BuildingStats.GetAttackCooldown(BuildingType.AutoTower, race))).Append('/')
                    .Append(N(BuildingStats.GetAttackRange(BuildingType.AutoTower, race))).Append('/')
                    .Append(BuildingStats.GetGoldCost(BuildingType.AutoTower, race));
            return sb.ToString();
        }

        private void WriteProd(FrameTrial'''))
sub(H,
('''        private static BalancingFrameLog s_frameLog;
''','''        private static BalancingFrameLog s_frameLog;
        // [측정용] 「수비 타워」 시험의 [HOMEDEF] 기록. 위와 같은 실행에서만 만든다.
        private static BalancingHomeDefLog s_homeLog;
'''),
('''            ParseArgs();
            if (s_specs.Count == 0)''','''            // 수비 타워 행동(-homeDefense on|off). 인자가 없으면 off.
            if (!HomeDefenseTrial.TryRead(Environment.GetCommandLineArgs(), out bool homeDefense, out string homeError))
            {
                Debug.LogError("[Balancing] " + homeError);
                EditorApplication.Exit(2);
                return;
            }
            HomeDefenseTrial.Enabled = homeDefense;

            ParseArgs();
            if (s_specs.Count == 0)'''),
('''            if (frameAt >= 0 && frameAt + 1 < frameArgs.Length)
                s_frameLog = new BalancingFrameLog(frameArgs[frameAt + 1], s_checkpointSec, s_forcedSec);
''','''            if (frameAt >= 0 && frameAt + 1 < frameArgs.Length)
            {
                s_frameLog = new BalancingFrameLog(frameArgs[frameAt + 1], s_checkpointSec, s_forcedSec);
                s_homeLog = new BalancingHomeDefLog(() => s_collector.ElapsedGameSec());
            }
'''),
('''            s_frameLog?.Begin(record); // [FRAME] 기록(켰을 때만)
''','''            s_frameLog?.Begin(record); // [FRAME] 기록(켰을 때만)
            s_homeLog?.Begin(record.MatchKey); // [HOMEDEF] 기록(켰을 때만)
'''),
('''            record.Frames = frames;
''','''            var homeOwner = UnityEngine.Object.FindFirstObjectByType<GameBootstrapper>();
            if (homeOwner != null)
                s_homeLog?.End(homeOwner.GetAiForDiagnostics(TeamId.Blue), homeOwner.GetAiForDiagnostics(TeamId.Red));
            record.Frames = frames;
'''))
