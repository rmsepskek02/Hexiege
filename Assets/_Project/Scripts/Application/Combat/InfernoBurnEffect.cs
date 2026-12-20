using Hexiege.Domain;

namespace Hexiege.Application
{
    /// <summary>Configured burn applied to the surviving enemy unit after an Inferno impact.</summary>
    internal readonly struct InfernoBurnEffect
    {
        public float DamagePerSecond { get; }
        public float Duration { get; }

        public InfernoBurnEffect(float damagePerSecond, float duration)
        {
            DamagePerSecond = damagePerSecond;
            Duration = duration;
        }

        public bool TrySelectTarget(UnitData attacker, IDamageable target, bool attackerMayBeInactive,
            out UnitData victim)
        {
            victim = target as UnitData;
            return attacker != null && (attacker.IsAlive || attackerMayBeInactive)
                && victim != null && victim.IsAlive && victim.Team != attacker.Team;
        }
    }
}
