using Hexiege.Domain;

namespace Hexiege.Application.Combat.Sequencing
{
    /// <summary>유닛 공격을 예약하고 결과를 내는 경로다. C3 지원 등급이나 경기 모드와는 별개다.</summary>
    public enum UnitAttackDeliveryRoute
    {
        TimedImpact,
        ServerProjectile,
        TravelingWave,
        HealCast
    }

    public static class UnitAttackDeliveryPolicy
    {
        /// <summary>All supplied targets have passed the caller's current lifetime and range checks.</summary>
        public static EntityRef ChooseCommittedActionTarget(EntityRef retained, EntityRef actionTarget, EntityRef nearest)
            => retained.IsValid ? retained : actionTarget.IsValid ? actionTarget : nearest;

        /// <summary>Mode 4 fixes the native delivery owner at match start, even while its view is attaching.</summary>
        public static bool OwnsNativePresentation(bool deliveryIdentified, bool presenterReady, CombatPipelineMode mode)
            => deliveryIdentified && (presenterReady || mode == CombatPipelineMode.CommittedRouteCombat);

        /// <summary>예약과 화면 표시가 같은 유형 판정을 사용하되 기존 피해·회복 writer를 유지한다.</summary>
        public static UnitAttackDeliveryRoute Resolve(UnitType type, bool isHealer)
        {
            if (isHealer)
                return UnitAttackDeliveryRoute.HealCast;
            if (type == UnitType.TorrentSpirit)
                return UnitAttackDeliveryRoute.TravelingWave;
            return ServerProjectileDeliveryPolicy.IsProjectileUnit(type)
                ? UnitAttackDeliveryRoute.ServerProjectile
                : UnitAttackDeliveryRoute.TimedImpact;
        }
    }
}
