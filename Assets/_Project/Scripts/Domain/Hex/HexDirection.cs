// ============================================================================
// HexDirection.cs
// 육각형 타일의 6가지 이동 방향을 정의하고,
// 각 방향으로 이동했을 때의 큐브 좌표 변화량(오프셋)을 제공.
//
// 육각형 방향 배치 (Flat-top 기준):
//
//       NW    NE
//        \   /
//    W — (중심) — E
//        /   \
//       SW    SE
//
// 주요 용도:
//   - 인접 타일 탐색: grid.GetNeighbors()에서 6방향 순회
//   - 경로탐색: HexPathfinder에서 이웃 노드 탐색
//   - 방향 전환: FacingDirection에서 이동방향 → 스프라이트 매핑
//
// 사용 예시:
//   HexCoord neighbor = HexDirection.E.Neighbor(origin);  // origin 동쪽 타일
//   HexDirection opposite = HexDirection.NE.Opposite();   // SW 반환
// ============================================================================

namespace Hexiege.Domain
{
    /// <summary>
    /// 육각형 6방향. 시계 방향 순서 (NE → E → SE → SW → W → NW).
    /// int 값 0~5로 배열 인덱스로 직접 사용 가능.
    /// </summary>
    public enum HexDirection
    {
        NE = 0,   // 북동 (오른쪽 위)
        E = 1,    // 동 (오른쪽)
        SE = 2,   // 남동 (오른쪽 아래)
        SW = 3,   // 남서 (왼쪽 아래)
        W = 4,    // 서 (왼쪽)
        NW = 5    // 북서 (왼쪽 위)
    }

    /// <summary>
    /// HexDirection에 대한 확장 메서드 모음.
    /// 방향별 좌표 오프셋, 이웃 좌표 계산, 반대 방향 계산 등 제공.
    /// </summary>
    public static class HexDirectionExtensions
    {
        // 각 방향으로 이동 시 큐브 좌표(Q, R)의 변화량.
        // 인덱스가 HexDirection enum 값과 일치.
        //
        //  방향  |  Q변화  |  R변화
        // ------+---------+--------
        //  NE   |   +1    |   -1
        //  E    |   +1    |    0
        //  SE   |    0    |   +1
        //  SW   |   -1    |   +1
        //  W    |   -1    |    0
        //  NW   |    0    |   -1
        private static readonly HexCoord[] Offsets =
        {
            new HexCoord(+1, -1), // NE: Q+1, R-1
            new HexCoord(+1,  0), // E:  Q+1, R 그대로
            new HexCoord( 0, +1), // SE: Q 그대로, R+1
            new HexCoord(-1, +1), // SW: Q-1, R+1
            new HexCoord(-1,  0), // W:  Q-1, R 그대로
            new HexCoord( 0, -1), // NW: Q 그대로, R-1
        };

        /// <summary> 전체 방향 수 (6). for문 상한으로 사용. </summary>
        public const int Count = 6;

        /// <summary>
        /// 이 방향의 큐브 좌표 오프셋을 반환.
        /// 예: HexDirection.E.Offset() → HexCoord(+1, 0)
        /// </summary>
        public static HexCoord Offset(this HexDirection dir)
        {
            return Offsets[(int)dir];
        }

        /// <summary>
        /// origin 타일에서 이 방향으로 한 칸 이동한 이웃 좌표를 반환.
        /// 예: HexDirection.NE.Neighbor(origin) → origin + (1, -1)
        /// </summary>
        public static HexCoord Neighbor(this HexDirection dir, HexCoord origin)
        {
            return origin + Offsets[(int)dir];
        }

        /// <summary>
        /// 반대 방향을 반환. (NE↔SW, E↔W, SE↔NW)
        /// 내부적으로 인덱스를 +3 하면 정반대 방향.
        /// </summary>
        public static HexDirection Opposite(this HexDirection dir)
        {
            return (HexDirection)(((int)dir + 3) % Count);
        }

        /// <summary>
        /// 팀 상대 방향 순서의 시작 오프셋. Blue는 0(NE부터), Red는 3(SW부터).
        /// 맵이 180도 회전 대칭이라 절대 방향 순서를 양 진영에 똑같이 쓰면
        /// 한쪽은 전방(NE=적 방향) 우선, 다른 쪽은 후방 우선이 되어 진영 편향이 된다.
        /// Red 순서를 +3 회전하면 양쪽 모두 자기 기준 전방부터 같은 순서로 탐색한다.
        /// </summary>
        public static int TeamOrderOffset(TeamId team)
        {
            return team == TeamId.Red ? 3 : 0;
        }

        /// <summary>
        /// 팀 상대 순서 orderIndex(0~5)번째 방향.
        /// Blue: NE→E→SE→SW→W→NW (기존 절대 순서 그대로)
        /// Red:  SW→W→NW→NE→E→SE (180도 회전)
        /// </summary>
        public static HexDirection DirectionForTeamOrder(TeamId team, int orderIndex)
        {
            return (HexDirection)((TeamOrderOffset(team) + orderIndex) % Count);
        }

        /// <summary>
        /// 동거리 타이브레이크용 팀 상대 좌표 비교(Q→R).
        /// Blue는 절대 좌표 그대로, Red는 180도 회전 좌표(-Q,-R)로 비교해
        /// 회전 대칭 위치의 후보가 양 진영에서 같은 규칙으로 뽑히게 한다.
        /// </summary>
        public static int CompareTeamRelative(TeamId team, HexCoord a, HexCoord b)
        {
            int sign = team == TeamId.Red ? -1 : 1;
            int byQ = (sign * a.Q).CompareTo(sign * b.Q);
            return byQ != 0 ? byQ : (sign * a.R).CompareTo(sign * b.R);
        }

        /// <summary>
        /// 임의 오프셋 기준 방향 순서의 orderIndex(0~5)번째 방향.
        /// </summary>
        public static HexDirection DirectionForOrder(int orderOffset, int orderIndex)
        {
            return (HexDirection)(((orderOffset + orderIndex) % Count + Count) % Count);
        }

        /// <summary>
        /// 팀 맥락이 없는 탐색에서 목표 방향 상대 순서의 시작 오프셋.
        /// 목표가 출발보다 북쪽(R 작음)이거나 같은 R에서 동쪽이면 0(기존 NE부터),
        /// 남쪽이거나 같은 R에서 서쪽이면 3(SW부터, 180도 회전).
        /// 절대 순서를 양쪽에 똑같이 쓰면 북행은 전방 우선, 남행은 후방 우선이 되어
        /// 진영 편향이 된다. 반구 기준이라 회전 대칭 위치에서는 오프셋도 +3 회전하고,
        /// 북행(Blue의 적 성 방향) 순서는 기존과 동일하게 유지된다.
        /// </summary>
        public static int OrderOffsetToward(HexCoord from, HexCoord to)
        {
            if (to.R != from.R) return to.R < from.R ? 0 : 3;
            return to.Q < from.Q ? 3 : 0;
        }

        /// <summary>
        /// from에서 to로 향하는 한 칸 방향. 인접하지 않은 좌표면 null.
        /// </summary>
        public static HexDirection? DirectionBetween(HexCoord from, HexCoord to)
        {
            for (int i = 0; i < Count; i++)
            {
                HexDirection dir = (HexDirection)i;
                if (dir.Neighbor(from) == to) return dir;
            }
            return null;
        }

        /// <summary>
        /// from→to 방향 상대 순서에서 dir의 순위(0이 가장 먼저).
        /// 동률 후보 비교에서 절대 좌표(Q→R) 대신 쓴다.
        /// </summary>
        public static int DirectionRankToward(HexCoord from, HexCoord to, HexDirection dir)
        {
            return ((int)dir - OrderOffsetToward(from, to) + Count) % Count;
        }
    }
}
