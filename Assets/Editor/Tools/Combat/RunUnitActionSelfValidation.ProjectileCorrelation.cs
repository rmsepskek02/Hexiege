using System;
using System.Collections.Generic;
using System.Reflection;
using Hexiege.Application;
using Hexiege.Application.Combat.Sequencing;
using Hexiege.Domain;
using Hexiege.Infrastructure;
using UniRx;
using UnityEngine;

namespace Hexiege.Editor.Combat
{
    public static partial class RunUnitActionSelfValidation
    {
        public static void ValidateInfernoNativeBurnScope()
        {
            var dataField = typeof(UnitStats).GetField("_data", BindingFlags.Static | BindingFlags.NonPublic);
            var oldStats = (IReadOnlyDictionary<UnitType, UnitStats.StatValues>)dataField.GetValue(null);
            try
            {
                UnitStats.Initialize(new Dictionary<UnitType, UnitStats.StatValues>
                {
                    [UnitType.InfernoSpirit] = new UnitStats.StatValues { MaxHp = 1000, AttackPower = 10 },
                    [UnitType.LittleKnight] = new UnitStats.StatValues { MaxHp = 1000 }
                });
                using (var fixture = new ProjectileFixture(UnitType.InfernoSpirit))
                {
                    var effects = (System.Collections.IList)typeof(UnitCombatUseCase)
                        .GetField("_activeTimedEffects", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(fixture.Combat);
                    var instance = new AttackerInstanceId(7);
                    var first = new AttackPresentationScope(instance, new AttackSequenceId(1), 0);
                    var next = new AttackPresentationScope(instance, new AttackSequenceId(2), 0);
                    Launch(first, 1d);
                    Require(effects.Count == 1, "Inferno impact must create one burn attachment.");
                    object attachment = effects[0];
                    Type type = attachment.GetType();
                    var scope = type.GetField("NativeBurnScope");
                    var generation = type.GetField("NativeBurnGeneration");
                    var tick = type.GetField("NativeBurnTick");
                    var actualDamage = type.GetField("NativeBurnActualDamage");
                    Require(first.Equals(scope.GetValue(attachment)) && (ulong)generation.GetValue(attachment) == 1,
                        "First burn must retain its projectile scope.");
                    int before = fixture.Victim.Hp;
                    fixture.Combat.TickTimedEffects(1f);
                    Require((int)tick.GetValue(attachment) == 1 && fixture.Victim.Hp < before
                            && (int)actualDamage.GetValue(attachment) == before - fixture.Victim.Hp,
                        "A scoped burn tick must advance once and apply actual damage.");
                    Launch(next, 3d);
                    Require(effects.Count == 1 && ReferenceEquals(effects[0], attachment)
                            && next.Equals(scope.GetValue(attachment)) && (ulong)generation.GetValue(attachment) == 2
                            && (int)tick.GetValue(attachment) == 0,
                        "Refreshing a burn must change generation and scope and reset the tick ordinal.");
                    fixture.Combat.ApplyDamageOverTime(fixture.Attacker, fixture.Victim, 10f, 3f, 1f);
                    fixture.Combat.TickTimedEffects(1f);
                    Require(!((AttackPresentationScope)scope.GetValue(attachment)).IsValid && (int)tick.GetValue(attachment) == 0,
                        "An unscoped overwrite must clear native attribution while keeping timed damage active.");
                    var final = new AttackPresentationScope(instance, new AttackSequenceId(3), 0);
                    Launch(final, 5d);
                    fixture.Attacker.TakeDamage(fixture.Attacker.Hp);
                    fixture.Spawn.RemoveUnit(fixture.Attacker.Id);
                    before = fixture.Victim.Hp;
                    fixture.Combat.TickTimedEffects(3f);
                    Require(effects.Count == 0 && !((AttackPresentationScope)scope.GetValue(attachment)).IsValid
                            && (int)tick.GetValue(attachment) == 3 && fixture.Victim.Hp < before
                            && (int)actualDamage.GetValue(attachment) == before - fixture.Victim.Hp,
                        "A burn must retain real tick accounting after source death and close at natural expiry.");

                    void Launch(AttackPresentationScope attack, double due)
                    {
                        Require(fixture.Combat.TryReserveProjectileLaunch(fixture.Attacker, fixture.Victim.Id, true, due, 0, attack),
                            "Inferno launch must reserve.");
                        fixture.Tick(due);
                        fixture.Tick(due + 1d);
                    }
                }
                using (var fixture = new ProjectileFixture(UnitType.InfernoSpirit))
                {
                    var scope = new AttackPresentationScope(new AttackerInstanceId(8), new AttackSequenceId(1), 0);
                    Require(fixture.Combat.TryReserveProjectileLaunch(fixture.Attacker, fixture.Victim.Id, true, 1d, 0, scope),
                        "Inferno target-lifetime fixture must reserve its attack.");
                    fixture.Tick(1d);
                    fixture.Tick(2d);
                    var effects = (System.Collections.IList)typeof(UnitCombatUseCase)
                        .GetField("_activeTimedEffects", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(fixture.Combat);
                    Require(effects.Count == 1, "Scoped burn must be active before target replacement.");
                    object attachment = effects[0];
                    var scopeField = attachment.GetType().GetField("NativeBurnScope");
                    Require(scope.Equals(scopeField.GetValue(attachment)), "Replacement case must start with valid scoped burn.");
                    fixture.Spawn.RemoveUnit(fixture.Victim.Id);
                    UnitData replacement = fixture.Spawn.SpawnUnitWithId(
                        fixture.Victim.Id, UnitType.LittleKnight, TeamId.Red, fixture.Victim.Position);
                    Require(replacement != null, "Replacement must reuse the numeric ID.");
                    fixture.Combat.TickTimedEffects(1f);
                    Require(!((AttackPresentationScope)scopeField.GetValue(attachment)).IsValid
                            && (int)attachment.GetType().GetField("NativeBurnTick").GetValue(attachment) == 0,
                        "Target replacement must close the old scope before any existing writer activity on the new object.");
                }
            }
            finally
            {
                dataField.SetValue(null, oldStats);
            }
            Debug.Log("[UAS-DIAG] Inferno native burn scope PASS: impact, tick, refresh, unscoped overwrite, expiry after source death, target replacement.");
        }

        public static void ValidateQuakeCanonicalResultOrdinals()
        {
            var dataField = typeof(UnitStats).GetField("_data", BindingFlags.Static | BindingFlags.NonPublic);
            var oldStats = (IReadOnlyDictionary<UnitType, UnitStats.StatValues>)dataField.GetValue(null);
            try
            {
                UnitStats.Initialize(new Dictionary<UnitType, UnitStats.StatValues>
                {
                    [UnitType.QuakeSpirit] = new UnitStats.StatValues { MaxHp = 1000, AttackPower = 20 },
                    [UnitType.LittleKnight] = new UnitStats.StatValues { MaxHp = 1000 }
                });
                using (var fixture = new ProjectileFixture(UnitType.QuakeSpirit))
                {
                    UnitData secondary = fixture.Spawn.SpawnUnitWithId(9702, UnitType.LittleKnight, TeamId.Red, new HexCoord(1, 1));
                    UnitData outside = fixture.Spawn.SpawnUnitWithId(9703, UnitType.LittleKnight, TeamId.Red, new HexCoord(2, 1));
                    BuildingData building = fixture.BuildingsUseCase.PlaceBuildingWithId(
                        fixture.Victim.Id, BuildingType.Castle, TeamId.Red, new HexCoord(2, 0));
                    Require(secondary != null && outside != null && building != null,
                        "Quake fixture needs an in-area unit, equal-ID building, and a unit outside the area.");
                    fixture.Positions.Units[secondary.Id] = new Vector3(2.3f, 0f, 0.1f);
                    fixture.Positions.Units[outside.Id] = new Vector3(3.2f, 0f, 0.1f);
                    fixture.Positions.Buildings[building.Id] = new Vector3(2.5f, 0f, 0.1f);
                    int primaryBefore = fixture.Victim.Hp;
                    int secondaryBefore = secondary.Hp;
                    int buildingBefore = building.Hp;
                    var key = new AttackResultKey(new AttackerInstanceId(1), new AttackSequenceId(1), 0,
                        (int)EntityKind.Unit, fixture.Victim.Id, 1, 0);
                    var result = fixture.Combat.ApplyAttackDamageObservedWithPresentationBundle(
                        fixture.Attacker, fixture.Victim.Id, true, AttackDamageApplyStatus.Applied, key);
                    Require(result.IsComplete && result.PrimaryObservation.Status == AttackDamageApplyStatus.Applied
                            && result.Facts.Length == 3 && fixture.VictimDamage.Count == 1,
                        "Quake must record one primary write and two splash facts.");

                    RequireFact(result.Facts[0], fixture.Victim, EntityKind.Unit, 1, 0, primaryBefore);
                    RequireFact(result.Facts[1], secondary, EntityKind.Unit, 2, 0, secondaryBefore);
                    RequireFact(result.Facts[2], building, EntityKind.Building, 2, 1, buildingBefore);
                    Require(result.Facts[1].AppliedAmount == 10 && outside.Hp == outside.MaxHp,
                        "Quake area must apply the existing 50% splash once and exclude targets outside the configured radius.");
                }
            }
            finally
            {
                dataField.SetValue(null, oldStats);
            }

            Debug.Log("[UAS-DIAG] Quake canonical result ordinals PASS: primary, splash unit, equal-ID splash building.");

            void RequireFact(AppliedAttackPresentationFact fact, IDamageable target, EntityKind kind, int effect, int ordinal, int before)
            {
                Require(fact.VictimKind == (int)kind && fact.VictimId == target.Id && fact.EffectKind == effect && fact.ResultOrdinal == ordinal
                        && fact.ResultingHp == target.Hp && fact.AppliedAmount > 0 && fact.AppliedAmount == before - target.Hp,
                    $"Quake fact {ordinal} must match the target kind, ID and actual HP change.");
            }
        }

        public static void ValidateNativeTorrentCorrelation()
        {
            var dataField = typeof(UnitStats).GetField("_data", BindingFlags.Static | BindingFlags.NonPublic);
            var oldStats = (IReadOnlyDictionary<UnitType, UnitStats.StatValues>)dataField.GetValue(null);
            try
            {
                UnitStats.Initialize(new Dictionary<UnitType, UnitStats.StatValues>
                {
                    [UnitType.TorrentSpirit] = new UnitStats.StatValues
                    {
                        MaxHp = 1000, AttackPower = 10, HitFrameTimes = new[] { 0.5f }
                    },
                    [UnitType.LittleKnight] = new UnitStats.StatValues { MaxHp = 1000 }
                });
                using (var fixture = new ProjectileFixture(UnitType.TorrentSpirit))
                {
                    var scope = new AttackPresentationScope(new AttackerInstanceId(1), new AttackSequenceId(1), 0);
                    int allocations = 0;
                    AttackPresentationScope Allocate(UnitData attacker)
                    {
                        Require(ReferenceEquals(attacker, fixture.Attacker), "Torrent must allocate for the reserved attacker object.");
                        allocations++;
                        return scope;
                    }

                    double waveTime = 1.5d;
                    fixture.Combat.SetWaveClock(() => waveTime);
                    fixture.Combat.SetWaveDeliveryEnabled(true);
                    fixture.Combat.SetWavePresentationOwned(true);
                    UnitData fullAlly = fixture.Spawn.SpawnUnitWithId(
                        9702, UnitType.LittleKnight, TeamId.Blue, new HexCoord(1, 1));
                    Require(fullAlly != null && fullAlly.Hp == fullAlly.MaxHp, "Torrent fixture needs a full-HP ally.");
                    fixture.Positions.Units[fullAlly.Id] = new Vector3(1.1f, 0f, 0.1f);
                    UnitData woundedAlly = fixture.Spawn.SpawnUnitWithId(
                        9703, UnitType.LittleKnight, TeamId.Blue, new HexCoord(0, 1));
                    Require(woundedAlly != null, "Torrent fixture needs a wounded ally.");
                    fixture.Positions.Units[woundedAlly.Id] = new Vector3(1.5f, 0f, 0.1f);
                    woundedAlly.TakeDamage(10);
                    int woundedBefore = woundedAlly.Hp;
                    UnitData bufferedEnemy = fixture.Spawn.SpawnUnitWithId(
                        9704, UnitType.LittleKnight, TeamId.Red, new HexCoord(2, 1));
                    BuildingData sameIdBuilding = fixture.BuildingsUseCase.PlaceBuildingWithId(
                        9704, BuildingType.Castle, TeamId.Red, new HexCoord(2, 0));
                    Require(bufferedEnemy != null && sameIdBuilding != null, "Wave fixture needs equal-ID targets of both types.");
                    fixture.Positions.Units[bufferedEnemy.Id] = new Vector3(2.3f, 0f, 0.1f);
                    fixture.Positions.Buildings[sameIdBuilding.Id] = new Vector3(2.4f, 0f, 0.1f);
                    int buildingBefore = sameIdBuilding.Hp;
                    UnitData replacement = null;
                    var spawned = new List<WavePresentationSpawn>();
                    var contacts = new List<WavePresentationContact>();
                    fixture.Combat.WaveSpawned += spawned.Add;
                    fixture.Combat.WaveContactConfirmed += contacts.Add;
                    UnitActionPoseSample commitPose = ProjectileFixtureCommitPose(fixture.Victim.Id);
                    Require(!fixture.Combat.TryReserveTorrentLaunch(fixture.Attacker, -1, true, 1d, 0d, Allocate)
                            && allocations == 0, "A rejected Torrent reservation must allocate no attack scope.");
                    Require(!fixture.Combat.TryReserveTorrentLaunch(fixture.Attacker, fixture.Victim.Id, true, 1d, 0d,
                            _ => default, requireAttackScope: true, commitPose: commitPose),
                        "Torrent must reject a committed reservation if its required scope cannot be allocated.");
                    Require(fixture.Combat.TryReserveTorrentLaunch(fixture.Attacker, fixture.Victim.Id, true, 1d, 0d,
                            Allocate, requireAttackScope: true, commitPose: commitPose)
                            && allocations == 1, "A successful Torrent reservation must allocate exactly one attack scope.");
                    fixture.Combat.TickTorrentLaunches(1d);
                    Require(spawned.Count == 0, "Torrent must wait until its reserved due time.");
                    fixture.Combat.TickTorrentLaunches(1.5d);
                    var active = (System.Collections.IList)typeof(UnitCombatUseCase)
                        .GetField("_activeWaves", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(fixture.Combat);
                    Require(active.Count == 1 && spawned.Count == 1, "Exactly one Torrent wave must spawn.");
                    object activeWave = active[0];
                    Type waveType = activeWave.GetType();
                    var observed = (AttackPresentationScope)waveType.GetField("AttackScope").GetValue(activeWave);
                    Require(observed.Equals(scope), "The active wave must retain the scope created at reservation.");
                    Require((ulong)waveType.GetField("ActionRevision").GetValue(activeWave) == 2
                            && commitPose.TargetAimDirection.Equals(waveType.GetField("CommittedAim").GetValue(activeWave)),
                        "The wave launch must advance the actual reservation revision and preserve the captured aim.");
                    var snapshot = new List<WavePresentationSpawn>();
                    fixture.Combat.CopyActiveWaveSpawns(snapshot);
                    Require(spawned[0].AttackScope.Equals(scope) && snapshot.Count == 1
                            && snapshot[0].Key.Equals(spawned[0].Key) && snapshot[0].AttackScope.Equals(scope),
                        "The live and late-join spawn contracts must carry the reservation scope.");
                    var decode = typeof(NetworkCombatController).GetMethod(
                        "DecodeNativeWaveScope", BindingFlags.Static | BindingFlags.NonPublic);
                    Require(decode != null, "The client wave scope decoder must exist.");
                    AttackPresentationScope Decode(ulong instance, ulong sequence)
                        => (AttackPresentationScope)decode.Invoke(null, new object[] { instance, sequence });
                    Require(Decode(ulong.MaxValue, ulong.MaxValue).Equals(
                                new AttackPresentationScope(new AttackerInstanceId(ulong.MaxValue), new AttackSequenceId(ulong.MaxValue), 0))
                            && !Decode(0, 0).IsValid && !Decode(0, 1).IsValid && !Decode(1, 0).IsValid,
                        "The wave decoder must preserve full-width IDs and omit missing or partial scope.");

                    waveTime += 10d;
                    var completionOutcomes = new List<string>();
                    void RecordCompletion(string message, string stackTrace, LogType type)
                    {
                        if (message.Contains("stage=native-wave-completion")) completionOutcomes.Add(message);
                    }
                    UnityEngine.Application.logMessageReceived += RecordCompletion;
                    try
                    {
                        using (GameEvents.OnEntityDamaged.Subscribe(evt =>
                        {
                            if (!ReferenceEquals(evt.Entity, fixture.Victim)) return;
                            fixture.Victim.TakeDamage(5);
                            fixture.Spawn.RemoveUnit(bufferedEnemy.Id);
                            replacement = fixture.Spawn.SpawnUnitWithId(
                                bufferedEnemy.Id, UnitType.LittleKnight, TeamId.Red, bufferedEnemy.Position);
                        }))
                            WithCommittedRouteCombat(() => fixture.Combat.TickWaves(10f));
                        fixture.Combat.TickWaves(10f);
                    }
                    finally { UnityEngine.Application.logMessageReceived -= RecordCompletion; }
                    Require(completionOutcomes.Count == 4
                            && completionOutcomes[0].Contains("revision=3, outcome=HitApplied")
                            && completionOutcomes[1].Contains("revision=4, outcome=NoChange")
                            && completionOutcomes[2].Contains("revision=5, outcome=Heal")
                            && completionOutcomes[3].Contains("revision=6, outcome=HitApplied"),
                        "Torrent must report typed writer completion in actual contact order, without classifying heal or zero delta as damage.");
                    Require(active.Count == 0 && contacts.Count == 3 && contacts[0].Key.Equals(spawned[0].Key)
                            && contacts[0].AttackScope.Equals(scope) && contacts[0].VictimId == fixture.Victim.Id
                            && contacts[0].AppliedAmount == 10 && contacts[0].ResultingHp == fixture.Victim.Hp + 5
                            && contacts[0].Ordinal == 1 && !contacts[0].Heal && fullAlly.Hp == fullAlly.MaxHp
                            && contacts[1].Key.Equals(spawned[0].Key) && contacts[1].AttackScope.Equals(scope)
                            && contacts[1].Ordinal == 2 && contacts[1].Heal && contacts[1].VictimId == woundedAlly.Id
                            && woundedAlly.Hp == woundedAlly.MaxHp && contacts[1].AppliedAmount == woundedAlly.Hp - woundedBefore
                            && contacts[2].Ordinal == 3 && !contacts[2].VictimIsUnit && contacts[2].VictimId == sameIdBuilding.Id
                            && sameIdBuilding.Hp < buildingBefore && replacement != null
                            && replacement.Hp == replacement.MaxHp && bufferedEnemy.Hp == bufferedEnemy.MaxHp
                            && (int)waveType.GetField("NativePositiveContacts").GetValue(activeWave) == 3
                            && (int)waveType.GetField("NativeNoChangeContacts").GetValue(activeWave) == 1
                            && (ulong)waveType.GetField("ActionRevision").GetValue(activeWave) == 7
                            && allocations == 1,
                        "Torrent must observe full-HP healing separately without consuming a presentation ordinal.");

                    Require(fixture.Combat.TryReserveTorrentLaunch(fixture.Attacker, fixture.Victim.Id, true,
                            12d, 0d, Allocate, requireAttackScope: true, commitPose: commitPose),
                        "A scoped Torrent reservation must exist before the invalid-permit check.");
                    var reserved = (Array)typeof(UnitCombatUseCase).GetField(
                        "_torrentLaunches", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(fixture.Combat);
                    object pendingWave = reserved.GetValue(0);
                    pendingWave.GetType().GetField("AttackScope", BindingFlags.Instance | BindingFlags.NonPublic)
                        .SetValue(pendingWave, default(AttackPresentationScope));
                    reserved.SetValue(pendingWave, 0);
                    fixture.Combat.TickTorrentLaunches(13d);
                    Require(active.Count == 0 && spawned.Count == 1 && contacts.Count == 3,
                        "A consumed wave reservation with a missing required permit must not spawn or apply contacts.");
                    fixture.Spawn.RemoveUnit(fixture.Victim.Id);
                    UnitData replacementPrimary = fixture.Spawn.SpawnUnitWithId(
                        fixture.Victim.Id, UnitType.LittleKnight, TeamId.Red, fixture.Victim.Position);
                    Require(replacementPrimary != null && !fixture.Combat.TryReserveTorrentLaunch(
                                fixture.Attacker, fixture.Victim.Id, true, 14d, 0d,
                                Allocate, requireAttackScope: true, expectedTarget: fixture.Victim, commitPose: commitPose)
                            && allocations == 2,
                        "Torrent must reject an equal-ID replacement before allocating the captured target's scope.");
                }
            }
            finally
            {
                dataField.SetValue(null, oldStats);
            }
            Debug.Log("[UAS-DIAG] Native Torrent correlation PASS: rejected reservation, spawn, contact, retirement.");
        }

        public static void ValidateNativeProjectileCorrelation()
        {
            var decode = typeof(NetworkCombatController).GetMethod(
                "DecodeNativeProjectileScope", BindingFlags.Static | BindingFlags.NonPublic);
            Require(decode != null, "The client projectile scope decoder must exist.");
            AttackPresentationScope Decode(ulong instance, ulong sequence, int hit)
                => (AttackPresentationScope)decode.Invoke(null, new object[] { instance, sequence, hit });
            var expectedWireScope = new AttackPresentationScope(
                new AttackerInstanceId(ulong.MaxValue), new AttackSequenceId(1234), 2);
            Require(Decode(ulong.MaxValue, 1234, 2).Equals(expectedWireScope),
                "The client must decode full-width instance, sequence and hit fields.");
            Require(Decode(0, 0, 0).Equals(default(AttackPresentationScope))
                    && Decode(1, 0, 1).Equals(default(AttackPresentationScope))
                    && Decode(1, 1, -1).Equals(default(AttackPresentationScope)),
                "Missing or invalid native scope must decode to an omitted scope.");
            var dataField = typeof(UnitStats).GetField("_data", BindingFlags.Static | BindingFlags.NonPublic);
            var oldStats = (IReadOnlyDictionary<UnitType, UnitStats.StatValues>)dataField.GetValue(null);
            var stats = new Dictionary<UnitType, UnitStats.StatValues>();
            var projectileTypes = new List<UnitType>();
            foreach (UnitType type in Enum.GetValues(typeof(UnitType)))
            {
                if (!ServerProjectileDeliveryPolicy.IsProjectileUnit(type)) continue;
                projectileTypes.Add(type);
                stats[type] = new UnitStats.StatValues
                {
                    MaxHp = 1000, AttackPower = 10, HitFrameTimes = new[] { .25f, float.NaN }
                };
            }
            stats[UnitType.LittleKnight] = new UnitStats.StatValues { MaxHp = 1000 };
            Require(projectileTypes.Count == 7, "Native correlation must cover all seven projectile units.");
            try
            {
                UnitStats.Initialize(stats);
                foreach (UnitType type in projectileTypes)
                {
                    using (var fixture = new ProjectileFixture(type))
                    {
                        var instance = new AttackerInstanceId(1);
                        var sequence = new AttackSequenceId(1);
                        var launched = new AttackPresentationScope(instance, sequence, 0);
                        var cancelled = new AttackPresentationScope(instance, sequence, 1);
                        int allocations = 0;
                        AttackPresentationScope Allocate(UnitData attacker)
                        {
                            Require(ReferenceEquals(attacker, fixture.Attacker), "Projectile burst must allocate for its attacker object.");
                            allocations++;
                            return launched;
                        }
                        Require(!fixture.Combat.TryReserveProjectileAttack(
                                    fixture.Attacker, fixture.Victim.Id, true, .75d, 0d, Allocate)
                                && allocations == 0 && !fixture.Combat.HasPendingProjectileLaunch(fixture.Attacker),
                            type + " invalid second hit must reject the whole attack before allocation.");
                        foreach (float badOffset in new[] { -1f, float.NegativeInfinity, float.PositiveInfinity })
                        {
                            fixture.Attacker.HitFrameTimes[1] = badOffset;
                            Require(!fixture.Combat.TryReserveProjectileAttack(
                                        fixture.Attacker, fixture.Victim.Id, true, .75d, 0d, Allocate),
                                type + " invalid raw offset must be rejected before delay clamping.");
                        }
                        fixture.Attacker.HitFrameTimes[1] = 4.25f;
                        UnitActionPoseSample commitPose = ProjectileFixtureCommitPose(fixture.Victim.Id);
                        Require(!fixture.Combat.TryReserveProjectileAttack(
                                    fixture.Attacker, fixture.Victim.Id, true, -.125d, 0d, Allocate)
                                && allocations == 0 && !fixture.Combat.HasPendingProjectileLaunch(fixture.Attacker),
                            type + " negative clock must reject the whole attack even when each due is positive.");
                        Require(!fixture.Combat.TryReserveProjectileAttack(
                                    fixture.Attacker, fixture.Victim.Id, true, .75d, 0d, _ => default,
                                    requireAttackScope: true, commitPose: commitPose)
                                && !fixture.Combat.HasPendingProjectileLaunch(fixture.Attacker),
                            type + " missing required scope must leave the whole attack unreserved.");
                        Require(fixture.Combat.TryReserveProjectileAttack(
                                    fixture.Attacker, fixture.Victim.Id, true, .75d, 0d, Allocate,
                                    requireAttackScope: true, commitPose: commitPose)
                                && allocations == 1, type + " valid hits must reserve together under one scope.");
                        var cancels = new List<ProjectileLaunchCancelPresentation>();
                        fixture.Combat.ProjectileLaunchCancelled += cancels.Add;
                        fixture.Tick(1d);
                        Require(fixture.Launches.Count == 1 && fixture.Launches[0].AttackScope.Equals(launched)
                                && fixture.Launches[0].Key.Id == 1,
                            type + " launch must retain the first hit scope.");
                        var lifecycleRecords = (System.Collections.IList)typeof(UnitCombatUseCase).GetField(
                            "_projectiles", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(fixture.Combat);
                        object launchedRecord = lifecycleRecords[0];
                        Require((ulong)launchedRecord.GetType().GetField("ActionRevision").GetValue(launchedRecord) == 2
                                && commitPose.TargetAimDirection.Equals(launchedRecord.GetType().GetField("CommittedAim").GetValue(launchedRecord)),
                            type + " validated launch must progress the committed revision exactly once and preserve captured aim.");
                        fixture.Combat.CancelProjectileLaunches(fixture.Attacker, "move-command");
                        Require(cancels.Count == 1 && cancels[0].WithRevision(1).AttackScope.Equals(cancelled)
                                && !cancels[0].Key.Equals(fixture.Launches[0].Key),
                            type + " prelaunch cancellation must retain only the second hit scope and delivery key.");
                        int hpBefore = fixture.Victim.Hp;
                        Require(CountNativeProjectileResults(() => fixture.Tick(3d), "HitApplied") == 1,
                            type + " positive impact must record one canonical completion at lifecycle revision 3.");
                        Require(fixture.Impacts.Count == 1 && fixture.Impacts[0].AttackScope.Equals(launched)
                                && fixture.Impacts[0].Key.Equals(fixture.Launches[0].Key)
                                && fixture.Impacts[0].Outcome == ProjectileImpactOutcome.Hit
                                && fixture.Impacts[0].VictimIsUnit && fixture.Impacts[0].VictimId == fixture.Victim.Id
                                && fixture.VictimDamage.Count == 1 && fixture.Impacts[0].ResultingHp == fixture.Victim.Hp
                                && fixture.Impacts[0].AppliedAmount == hpBefore - fixture.Victim.Hp,
                            type + " impact must correlate the typed target and actual HP from exactly one write.");
                    }
                }
                using (var fixture = new ProjectileFixture(UnitType.Tank))
                {
                    var scope = new AttackPresentationScope(new AttackerInstanceId(3), new AttackSequenceId(4), 0);
                    fixture.Attacker.HitFrameTimes[1] = 4.25f;
                    Require(fixture.Combat.TryReserveProjectileAttack(fixture.Attacker, fixture.Victim.Id, true,
                        .75d, 0d, _ => scope, requireAttackScope: true, commitPose: ProjectileFixtureCommitPose(fixture.Victim.Id)),
                        "Scoped target-loss fixture must reserve.");
                    fixture.Tick(1d);
                    UnitData reused = null;
                    int hpBefore = 0;
                    fixture.Positions.OnUnitPositionRead = id =>
                    {
                        if (id != fixture.Victim.Id) return;
                        fixture.Positions.OnUnitPositionRead = null;
                        fixture.Spawn.RemoveUnit(fixture.Victim.Id);
                        reused = fixture.Spawn.SpawnUnitWithId(
                            fixture.Victim.Id, UnitType.LittleKnight, TeamId.Red, fixture.Victim.Position);
                        Require(reused != null, "Target-loss fixture must spawn a replacement with the same numeric ID.");
                        hpBefore = reused.Hp;
                    };
                    Require(CountNativeProjectileResults(() => fixture.Tick(3d), "Miss") == 1,
                        "A genuine lost target must record one canonical Miss.");
                    Require(reused != null && fixture.Impacts.Count == 1 && fixture.Impacts[0].Outcome == ProjectileImpactOutcome.TargetLost
                            && fixture.Impacts[0].AttackScope.Equals(scope)
                            && fixture.Impacts[0].Key.Equals(fixture.Launches[0].Key)
                            && fixture.Impacts[0].AppliedAmount == 0 && fixture.VictimDamage.Count == 0
                            && reused.Hp == hpBefore,
                        "A target-lost projectile keeps its native identity and must not write to the replaced target.");
                }
                using (var fixture = new ProjectileFixture(UnitType.Tank))
                {
                    fixture.Attacker.HitFrameTimes[1] = 4.25f;
                    fixture.Spawn.RemoveUnit(fixture.Victim.Id);
                    UnitData replacementTarget = fixture.Spawn.SpawnUnitWithId(
                        fixture.Victim.Id, UnitType.LittleKnight, TeamId.Red, fixture.Victim.Position);
                    int rejectedAllocations = 0;
                    Require(replacementTarget != null && !fixture.Combat.TryReserveProjectileAttack(
                                fixture.Attacker, fixture.Victim.Id, true, .75d, 0d,
                                _ => { rejectedAllocations++; return default; },
                                requireAttackScope: true, expectedTarget: fixture.Victim, commitPose: ProjectileFixtureCommitPose(fixture.Victim.Id))
                            && rejectedAllocations == 0 && !fixture.Combat.HasPendingProjectileLaunch(fixture.Attacker),
                        "Projectile must reject a replacement object before allocating the captured target's scope.");
                    var instance = new AttackerInstanceId(5);
                    var scope = new AttackPresentationScope(instance, new AttackSequenceId(1), 0);
                    Require(fixture.Combat.TryReserveProjectileAttack(fixture.Attacker, fixture.Victim.Id, true,
                            .75d, 0d, _ => scope, requireAttackScope: true, commitPose: ProjectileFixtureCommitPose(fixture.Victim.Id)),
                        "The forged-permit regression needs a scoped projectile reservation.");
                    fixture.Tick(1d);
                    var records = (System.Collections.IList)typeof(UnitCombatUseCase).GetField(
                        "_projectiles", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(fixture.Combat);
                    object flight = records[0];
                    flight.GetType().GetField("AttackScope").SetValue(flight,
                        new AttackPresentationScope(instance, new AttackSequenceId(2), 0));
                    Require(CountNativeProjectileResults(() => WithCommittedRouteCombat(() => fixture.Tick(3d)), null) == 0,
                        "A mismatched native permit must not be promoted to canonical Miss.");
                    Require(fixture.Impacts.Count == 1 && fixture.Impacts[0].Outcome == ProjectileImpactOutcome.TargetLost
                            && fixture.Impacts[0].AttackScope.Equals(scope) && fixture.Impacts[0].Key.Equals(fixture.Launches[0].Key)
                            && fixture.VictimDamage.Count == 0 && replacementTarget.Hp == replacementTarget.MaxHp,
                        "A mismatching launch and impact permit must not apply HP or produce a damage event.");
                }
            }
            finally
            {
                dataField.SetValue(null, oldStats);
            }
            Debug.Log("[UAS-DIAG] Native projectile correlation PASS: launch, impact, cancellation for seven unit types.");
        }

        private static UnitActionPoseSample ProjectileFixtureCommitPose(int targetId)
        {
            Require(UnitActionPoseSample.TryCreate(new EntityRef(EntityKind.Unit, targetId),
                    .1d, .1d, 1d, 0d, 2.1d, .1d, false, 0d, 0d, out var pose),
                "Projectile fixture must supply a validated target-locked commit pose.");
            return pose;
        }

        private static void WithCommittedRouteCombat(Action action)
        {
            Require(NetworkContext.ActiveCombatSchemaRevision == 0 && !NetworkContext.IsNetworkActive,
                "The committed route fixture requires idle network state.");
            Require(NetworkContext.TryBeginMatchPipelines(UnitMovementPipelineMode.ReducerAuthoritative,
                    CombatPipelineMode.CommittedRouteCombat, UnitAttackShadowProfileResolver.PresentationContractSchemaRevision, "fixture"),
                "The fixture must use the real mode 4 negotiation gate.");
            try { action(); }
            finally { NetworkContext.Reset(); }
        }

        private static int CountNativeProjectileResults(Action tick, string outcome)
        {
            int count = 0;
            void Observe(string message, string stackTrace, LogType type)
            {
                if (message.Contains("stage=native-canonical-result")
                    && (outcome == null || message.Contains("revision=3, outcome=" + outcome)))
                    count++;
            }

            UnityEngine.Application.logMessageReceived += Observe;
            try { tick(); }
            finally { UnityEngine.Application.logMessageReceived -= Observe; }
            return count;
        }
    }
}
