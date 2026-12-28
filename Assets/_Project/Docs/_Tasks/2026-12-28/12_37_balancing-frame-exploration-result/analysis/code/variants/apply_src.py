# 고정본 src-tower 를 복사한 src-frame 에 측정용 고침을 넣는다. 바꿀 자리는 파일 안에 정확히 한 번만 있어야 한다(아니면 멈춤).
#   python3 -I apply_src.py <src-frame 폴더>
import sys
R=sys.argv[1]+'/Assets/_Project/'
def ed(f,*pairs):
    p=R+f; b=open(p,encoding='utf-8',newline='').read(); crlf='\r\n' in b; t=b.replace('\r\n','\n')
    for a,c in pairs: assert t.count(a)==1,(f,t.count(a),a[:90]); t=t.replace(a,c)
    open(p,'w',encoding='utf-8',newline='').write(t.replace('\n','\r\n') if crlf else t)
U='Scripts/Application/UseCases/'; FT='Hexiege.Application.Services.FrameTrial.'
ed(U+'ResourceUseCase.cs',
("""            _incomeAccumulator[team] += miningCount * goldPerSecond * deltaTime * multiplier;
""","""            _incomeAccumulator[team] += miningCount * goldPerSecond * deltaTime * multiplier;
            int frameGoldBefore = _gold[team]; // [측정용] 채굴로 실제 늘어난 골드를 세기 위한 앞 값
"""),
("""            FlushWholeGold(_incomeAccumulator, team);
""","""            FlushWholeGold(_incomeAccumulator, team);
            """+FT+"""NoteIncome(team, _gold[team] - frameGoldBefore); // [측정용] 읽기만 한다
"""))
ed(U+'UnitProductionUseCase.cs',
("""            return _speedSource != null ? _speedSource.GetProductionSpeedMultiplier(team) : 1f;
""","""            // [측정용] 서든데스 배율. 켜지 않은 경기에서는 정확히 1이라 옛 값이 그대로 돌아간다.
            float skillMul = _speedSource != null ? _speedSource.GetProductionSpeedMultiplier(team) : 1f;
            float suddenMul = """+FT+"""Mul;
            return suddenMul == 1f ? skillMul : skillMul * suddenMul;
"""),
("""            DiagProductionTickBegin(state);
            state.ElapsedTime +=""","""            DiagProductionTickBegin(state);
            float frameBefore = state.ElapsedTime; // [측정용] 0이면 새 유닛을 시작한 것
            state.ElapsedTime +="""),
("""            if (state.ElapsedTime > state.RequiredTime)
                state.ElapsedTime = state.RequiredTime;

            if (state.ElapsedTime >= state.RequiredTime)
            {
                CompleteProduction(state);""","""            if (state.ElapsedTime > state.RequiredTime)
                state.ElapsedTime = state.RequiredTime;
            """+FT+"""NoteProdTick(state.BarracksId, frameBefore, deltaTime, speedMul,
                state.ElapsedTime >= state.RequiredTime); // [측정용] 걸린 시간만 잰다

            if (state.ElapsedTime >= state.RequiredTime)
            {
                CompleteProduction(state);"""),
("""                DiagProductionCompleted(state, type);
""","""                DiagProductionCompleted(state, type);
                """+FT+"""NoteProdDone(state.BarracksId, state.Team, type, state.RequiredTime); // [측정용]
"""),
("""                    _resource.SpendGold(state.Team, cost);
                    slot.IsCharged = true;
""","""                    int framePayBefore = _resource.GetGold(state.Team); // [측정용]
                    _resource.SpendGold(state.Team, cost);
                    """+FT+"""NoteUnitPaid(state.Team, slot.Type, framePayBefore - _resource.GetGold(state.Team));
                    slot.IsCharged = true;
"""),
("""                _resource.SpendGold(state.Team, cost);
                state.AutoCycleIndex""","""                int framePayBefore = _resource.GetGold(state.Team); // [측정용]
                _resource.SpendGold(state.Team, cost);
                """+FT+"""NoteUnitPaid(state.Team, type, framePayBefore - _resource.GetGold(state.Team));
                state.AutoCycleIndex"""))
ed(U+'UnitProductionUseCase.Queue.cs',
("""                _resource.SpendGold(state.Team, cost);
                s.IsCharged = true;
""","""                int framePayBefore = _resource.GetGold(state.Team); // [측정용]
                _resource.SpendGold(state.Team, cost);
                """+FT+"""NoteUnitPaid(state.Team, s.Type, framePayBefore - _resource.GetGold(state.Team));
                s.IsCharged = true;
"""),
("""            _resource.SpendGold(state.Team, cost);
            return true;
""","""            int framePayBefore = _resource.GetGold(state.Team); // [측정용] 실제로 줄어든 골드를 잰다
            _resource.SpendGold(state.Team, cost);
            """+FT+"""NoteUnitPaid(state.Team, type, framePayBefore - _resource.GetGold(state.Team));
            return true;
"""))
ed(U+'UnitCombatUseCase.cs',
# 공격력: 연구 → 상태 → 서든데스를 곱하고 반올림은 한 번
("""            if (_statusSystem == null) return baseAttack;
            float statusMul = _statusSystem.GetAttackMultiplier(attacker.Id);
""","""            // [측정용] 서든데스 배율도 같은 자리에서 곱하고 반올림은 마지막에 한 번 한다. 1이면 옛 계산 그대로다.
            float suddenMul = """+FT+"""Mul;
            if (_statusSystem == null)
                return suddenMul == 1f ? baseAttack : Mathf.Max(0, Mathf.RoundToInt(baseAttack * suddenMul));
            float statusMul = _statusSystem.GetAttackMultiplier(attacker.Id);
"""),
("""            if (statusMul == 1f) // 무변경 보장(부동소수 개입 없음).
""","""            if (statusMul == 1f && suddenMul == 1f) // 무변경 보장(부동소수 개입 없음).
"""),
("""            int effectiveAttack = Mathf.Max(0, Mathf.RoundToInt(baseAttack * statusMul));
""","""            int effectiveAttack = Mathf.Max(0, Mathf.RoundToInt(baseAttack * statusMul * suddenMul));
            if (suddenMul != 1f) """+FT+"""Sample(1, attacker, baseAttack * statusMul, effectiveAttack);
"""),
# 이동
("""                DiagSampleZoneMove(unit, zoneMoveMul, mul);
            }
            return mul;
""","""                DiagSampleZoneMove(unit, zoneMoveMul, mul);
            }
            // [측정용] 서든데스 배율. 빙결(0)은 곱해도 0이고, 꺼져 있으면(1) 곱하지 않는다.
            float suddenMul = """+FT+"""Mul;
            if (suddenMul != 1f)
            {
                """+FT+"""Sample(2, unit, mul, mul * suddenMul);
                mul *= suddenMul;
            }
            return mul;
"""),
# 유닛이 거는 독 · 화상: 거는 순간의 초당 피해에 곱한다(스킬의 화상은 다른 길이라 그대로다)
("""                        ApplyDamageOverTime(source, victim, _blastDotPerSecond, _blastDotDuration, BlastDotTickInterval, TimedDamageVisual.Poison, damageOrigin);
""","""                        frameAreaHits++; // [측정용] 이 폭발이 맞힌 수
                        if (ReferenceEquals(victim, target)) framePrimaryCounted = true;
                        ApplyDamageOverTime(source, victim, FrameSuddenDot(source, _blastDotPerSecond), _blastDotDuration, BlastDotTickInterval, TimedDamageVisual.Poison, damageOrigin);
"""),
("""                        ApplyDamageOverTime(source, victim, _infernoDotPerSecond, _infernoDotDuration, BlastDotTickInterval, TimedDamageVisual.Burn, damageOrigin);
""","""                        ApplyDamageOverTime(source, victim, FrameSuddenDot(source, _infernoDotPerSecond), _infernoDotDuration, BlastDotTickInterval, TimedDamageVisual.Burn, damageOrigin);
"""),
("""                var ctx = new SpecialAttackContext(
                    attacker, target, _unitSpawn.Units,
                    ApplyDamageToVictim, ResolveWorldPosition, SpawnWave,
""","""                // [측정용] 범위 공격 한 번이 맞힌 적의 수. 세기만 하고 피해 호출은 그대로 넘긴다.
                int frameAreaHits = 0;
                bool framePrimaryCounted = false;
                var ctx = new SpecialAttackContext(
                    attacker, target, _unitSpawn.Units,
                    (source, victim) => { frameAreaHits++; ApplyDamageToVictim(source, victim); }, ResolveWorldPosition, SpawnWave,
"""),
("""                    _buildingPlacement.Buildings, _quakeRadius, ApplyQuakeSplash,
""","""                    _buildingPlacement.Buildings, _quakeRadius,
                    (source, victim) => { frameAreaHits++; ApplyQuakeSplash(source, victim); },
"""),
("""                special.Apply(ctx);
""","""                special.Apply(ctx);
                // [측정용] 주 표적은 위의 단일 피해로 이미 맞았으므로 하나 더한다(폭발이 주 표적도 셌으면 더하지 않는다).
                // 파도(TorrentSpirit)는 시간이 걸리므로 파도가 끝날 때 TickWaves 에서 따로 센다. 화상(InfernoSpirit)은 한 명짜리라 뺀다.
                if (attacker.Type == UnitType.BattleAxe || attacker.Type == UnitType.MushroomBomber || attacker.Type == UnitType.QuakeSpirit)
                    """+FT+"""NoteArea(attacker, frameAreaHits + (framePrimaryCounted ? 0 : 1));
"""),
("""        /// <summary>
        /// 유닛의 이동속도 배율 = 팀 이동 연구 배율""","""        /// <summary>[측정용] 유닛이 거는 독 · 화상의 초당 피해에 서든데스 배율을 곱한다. 꺼져 있으면 그대로 돌려준다.</summary>
        private static float FrameSuddenDot(UnitData source, float perSecond)
        {
            float mul = """+FT+"""Mul;
            if (mul == 1f) return perSecond;
            """+FT+"""Sample(4, source, perSecond, perSecond * mul);
            return perSecond * mul;
        }

        /// <summary>
        /// 유닛의 이동속도 배율 = 팀 이동 연구 배율"""),
# 유닛의 치유(BloomFairy). 파도 회복은 공격력에서 나오므로 위에서 이미 곱해졌다
("""                : _bloomHealAmount;

""","""                : _bloomHealAmount;
            // [측정용] 서든데스가 켜졌으면 이번에 거는 회복 총량에 배율을 곱한다. 꺼져 있으면 그대로다.
            float suddenHealMul = """+FT+"""Mul;
            if (suddenHealMul != 1f)
            {
                int healBefore = healAmount;
                healAmount = Mathf.RoundToInt(healAmount * suddenHealMul);
                """+FT+"""Sample(8, healer, healBefore, healAmount);
            }

"""),
("""                    WaveDiagnosticEnd(wave);
                    _activeWaves.RemoveAt(w);
""","""                    WaveDiagnosticEnd(wave);
                    """+FT+"""NoteArea(wave.Caster, wave.FrameHits); // [측정용]
                    _activeWaves.RemoveAt(w);
"""),
("""                        _waveDamageBuffer.Add(unit); // 적 → 피해
""","""                    {
                        _waveDamageBuffer.Add(unit); // 적 → 피해
                        wave.FrameHits++;            // [측정용] 이 파도가 맞힌 적의 수
                    }
"""),
("""                    _waveBuildingBuffer.Add(building);
""","""                    _waveBuildingBuffer.Add(building);
                    wave.FrameHits++; // [측정용]
"""))
ed(U+'UnitCombatUseCase.cs',
("""        private sealed class ActiveWave
        {
""","""        private sealed class ActiveWave
        {
            public int FrameHits; // [측정용] 이 파도가 맞힌 적(유닛 · 건물)의 수
"""))
H='Tests/Editor/BalancingHarness.cs'
ed(H,
("""        private static double? s_unitLogSec;

""","""        private static double? s_unitLogSec;

        // [측정용] 「전체 틀 밸런싱」의 [FRAME] 기록. -frameArm <이름> 을 준 실행에서만 만든다.
        private const string FrameArmArg = "-frameArm";
        private static BalancingFrameLog s_frameLog;

"""),
("""            ParseArgs();
            if (s_specs.Count == 0)
""","""            // 서든데스 약안(-frameSudden 480:1.25). 값이 잘못됐으면 측정을 시작하지 않는다.
            if (!FrameTrial.TryConfigure(Environment.GetCommandLineArgs(), out string suddenError))
            {
                Debug.LogError("[Balancing] " + suddenError);
                EditorApplication.Exit(2);
                return;
            }

            ParseArgs();
            if (s_specs.Count == 0)
"""),
("""            EditorSceneManager.OpenScene("Assets/_Project/Scenes/Game.unity", OpenSceneMode.Single);
""","""            string[] frameArgs = Environment.GetCommandLineArgs();
            int frameAt = Array.IndexOf(frameArgs, FrameArmArg);
            if (frameAt >= 0 && frameAt + 1 < frameArgs.Length)
                s_frameLog = new BalancingFrameLog(frameArgs[frameAt + 1], s_checkpointSec, s_forcedSec);

            EditorSceneManager.OpenScene("Assets/_Project/Scenes/Game.unity", OpenSceneMode.Single);
"""),
("""        private static void ApplyOverride(BalancingMatchSpec spec, int matchIndex)
        {
""","""        private static void ApplyOverride(BalancingMatchSpec spec, int matchIndex)
        {
            FrameTrial.ResetMatch(); // 앞 경기의 서든데스 배율과 셈이 다음 경기에 남지 않게 한다

"""),
("""            double nextSampleAt = s_metrics.SampleSec;
""","""            s_frameLog?.Begin(record); // [FRAME] 기록(켰을 때만)

            double nextSampleAt = s_metrics.SampleSec;
"""),
("""                s_collector.UnitLog?.Tick(elapsed);
""","""                s_collector.UnitLog?.Tick(elapsed);
                s_frameLog?.Tick(elapsed);
"""),
("""                if (elapsed >= s_forcedSec)
                {
                    EvaluateForced""","""                // [측정용] 서든데스 약안: 정한 시각이 지난 첫 프레임에 한 번 켠다. 같은 시각의 땅 70% 승리가 먼저다.
                if (FrameTrial.SuddenConfigured && FrameTrial.Mul == 1f
                    && elapsed >= FrameTrial.SuddenStartSec && elapsed < s_forcedSec)
                {
                    FrameTrial.TurnOn();
                    Debug.Log(FormattableString.Invariant($"[SUDDEN] On Match={record.MatchKey} T={elapsed:F3} Mul={FrameTrial.Mul:0.###}"));
                }

                if (elapsed >= s_forcedSec)
                {
                    EvaluateForced"""),
("""            record.Frames = frames;
""","""            s_frameLog?.End(record.DurationGameSec > 0d ? record.DurationGameSec : s_collector.ElapsedGameSec());
            record.Frames = frames;
"""),
("""                BalancingMatchOverride.Disable();
""","""                BalancingMatchOverride.Disable();
                FrameTrial.ResetMatch();
                FrameTrial.Counting = false;
                FrameTrial.SuddenLog = null;
"""))
