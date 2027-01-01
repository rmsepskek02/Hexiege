// ============================================================================
// BuildingDisplayNames.cs
// 건물 종류(BuildingType) → 화면에 보여 주는 한글 이름.
//
// 왜 따로 두는가?
//   건물 창 제목이 BuildingType.ToString()(예: "TrainingCamp")을 그대로 보여 주고 있었다.
//   건물 이름이 필요한 화면은 둘이다 — 건물 창 제목(BuildingPanelBase)과 건물 배치 창의 칸 이름(BuildingPlacementUI).
//   두 곳이 같은 이름을 쓰도록 이 표 하나에서만 읽는다. 이름을 바꿀 때는 이 파일만 고친다.
//
// 종족마다 그림이 다른 공용 건물(방어 타워 · 마법 건물)은 종족별로 이름을 나눈다.
// 연구소와 채굴소는 세 종족의 하는 일이 같고 창 제목도 「연구소 강화」 하나라서 한 이름을 쓴다.
//
// 로그 · 네트워크 · 저장에는 이 이름을 쓰지 않는다(그쪽은 지금처럼 BuildingType 값 그대로).
// Presentation 레이어 — 표시 전용. Domain 의 열거형만 참조한다.
// ============================================================================

using Hexiege.Domain;

namespace Hexiege.Presentation
{
    /// <summary>건물 종류를 화면 표시용 한글 이름으로 바꾼다.</summary>
    public static class BuildingDisplayNames
    {
        /// <summary>
        /// 표시 이름을 돌려준다. 표에 없는 새 건물은 열거형 이름을 그대로 돌려주므로 화면이 비지 않는다.
        /// </summary>
        /// <param name="type">건물 종류.</param>
        /// <param name="race">건물 주인의 종족. 종족별로 그림이 다른 공용 건물의 이름을 가른다.</param>
        public static string Get(BuildingType type, RaceId race)
        {
            switch (type)
            {
                // ---------------- 비생산 건물 ----------------
                case BuildingType.Castle:         return "본기지";
                case BuildingType.MiningPost:     return "채굴소";
                case BuildingType.Research:       return "연구소";
                case BuildingType.FlightFacility: return "비행 시설";
                case BuildingType.HealShrine:     return "물안개 신전";
                case BuildingType.AutoTower:
                    return race switch
                    {
                        RaceId.Spirit        => "룬 탑",
                        RaceId.Transcendence => "덩굴탑",
                        _                    => "대포탑"
                    };
                case BuildingType.MagicBuilding:
                    return race == RaceId.Transcendence ? "버드나무 사당" : "마법 제단";

                // ---------------- 인간 생산 건물 ----------------
                case BuildingType.TrainingCamp:   return "훈련소";
                case BuildingType.WarAcademy:     return "전투 학교";
                case BuildingType.HumanBarracks:  return "병영";
                case BuildingType.Gunsmith:       return "총기 공방";
                case BuildingType.Armory:         return "무기고";
                case BuildingType.WeaponForge:    return "병기 공장";
                case BuildingType.Garage:         return "차고";
                case BuildingType.VehicleBay:     return "전차 격납고";

                // ---------------- 정령 생산 건물 ----------------
                case BuildingType.FireSpire:      return "불의 첨탑";
                case BuildingType.BlazeConduit:   return "화염 수로";
                case BuildingType.InfernoCore:    return "지옥불의 핵";
                case BuildingType.AquaSpring:     return "물의 샘";
                case BuildingType.TidalNexus:     return "밀물의 중심";
                case BuildingType.OceanicHeart:   return "바다의 심장";
                case BuildingType.StoneMound:     return "바위 언덕";
                case BuildingType.TerraForge:     return "대지의 화로";
                case BuildingType.GaeaSanctum:    return "대지의 성소";

                // ---------------- 초월 생산 건물 ----------------
                case BuildingType.PrimalAltar:    return "원시 제단";
                case BuildingType.PrimalDen:      return "원시 소굴";
                case BuildingType.PrimalSanctuary:return "원시 성소";
                case BuildingType.FeralAltar:     return "야생 제단";
                case BuildingType.FeralDen:       return "야생 소굴";
                case BuildingType.FeralSanctuary: return "야생 성소";
                case BuildingType.SporePatch:     return "포자 군락";
                case BuildingType.FloralNursery:  return "꽃 정원";

                default: return type.ToString();
            }
        }
    }
}
