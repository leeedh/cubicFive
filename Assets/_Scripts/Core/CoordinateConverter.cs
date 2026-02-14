using UnityEngine;

namespace CubicFive.Core
{
    /// <summary>
    /// 3D 좌표 (x, y, z)와 1차원 배열 인덱스 간의 변환을 담당하는 유틸리티 클래스
    /// 보드 크기: 7x7x7 = 343개 격자
    /// 인덱스 공식: index = x + (y * 7) + (z * 49)
    /// </summary>
    public static class CoordinateConverter
    {
        public const int BOARD_SIZE = 7;
        public const int TOTAL_CELLS = BOARD_SIZE * BOARD_SIZE * BOARD_SIZE; // 343

        /// <summary>
        /// 3D 좌표를 1차원 배열 인덱스로 변환
        /// </summary>
        /// <param name="x">X 좌표 (0-6)</param>
        /// <param name="y">Y 좌표 (0-6, 층)</param>
        /// <param name="z">Z 좌표 (0-6)</param>
        /// <returns>배열 인덱스 (0-342)</returns>
        public static int ToIndex(int x, int y, int z)
        {
            return x + (y * BOARD_SIZE) + (z * BOARD_SIZE * BOARD_SIZE);
        }

        /// <summary>
        /// Vector3Int를 1차원 배열 인덱스로 변환
        /// </summary>
        public static int ToIndex(Vector3Int coord)
        {
            return ToIndex(coord.x, coord.y, coord.z);
        }

        /// <summary>
        /// 1차원 배열 인덱스를 3D 좌표로 변환
        /// </summary>
        /// <param name="index">배열 인덱스 (0-342)</param>
        /// <returns>Vector3Int (x, y, z)</returns>
        public static Vector3Int ToCoord(int index)
        {
            int x = index % BOARD_SIZE;
            int y = (index / BOARD_SIZE) % BOARD_SIZE;
            int z = index / (BOARD_SIZE * BOARD_SIZE);
            return new Vector3Int(x, y, z);
        }

        /// <summary>
        /// 좌표가 보드 범위 내에 있는지 확인
        /// </summary>
        public static bool IsValidCoord(int x, int y, int z)
        {
            return x >= 0 && x < BOARD_SIZE &&
                   y >= 0 && y < BOARD_SIZE &&
                   z >= 0 && z < BOARD_SIZE;
        }

        /// <summary>
        /// Vector3Int 좌표가 보드 범위 내에 있는지 확인
        /// </summary>
        public static bool IsValidCoord(Vector3Int coord)
        {
            return IsValidCoord(coord.x, coord.y, coord.z);
        }

        /// <summary>
        /// 3D 그리드 좌표를 월드 좌표로 변환
        /// 보드 중심이 (0, 0, 0)이 되도록 오프셋 적용
        /// </summary>
        /// <param name="gridCoord">그리드 좌표 (0-6)</param>
        /// <param name="cellSpacing">격자 간격 (기본 1.0)</param>
        /// <returns>월드 좌표</returns>
        public static Vector3 GridToWorld(Vector3Int gridCoord, float cellSpacing = 1.0f)
        {
            float offset = (BOARD_SIZE - 1) / 2.0f; // 3.0
            return new Vector3(
                (gridCoord.x - offset) * cellSpacing,
                (gridCoord.y - offset) * cellSpacing,
                (gridCoord.z - offset) * cellSpacing
            );
        }

        /// <summary>
        /// 월드 좌표를 가장 가까운 그리드 좌표로 변환 (Smart Snapping)
        /// </summary>
        /// <param name="worldPos">월드 좌표</param>
        /// <param name="cellSpacing">격자 간격 (기본 1.0)</param>
        /// <returns>가장 가까운 그리드 좌표</returns>
        public static Vector3Int WorldToGrid(Vector3 worldPos, float cellSpacing = 1.0f)
        {
            float offset = (BOARD_SIZE - 1) / 2.0f;
            int x = Mathf.RoundToInt((worldPos.x / cellSpacing) + offset);
            int y = Mathf.RoundToInt((worldPos.y / cellSpacing) + offset);
            int z = Mathf.RoundToInt((worldPos.z / cellSpacing) + offset);

            // 범위 제한
            x = Mathf.Clamp(x, 0, BOARD_SIZE - 1);
            y = Mathf.Clamp(y, 0, BOARD_SIZE - 1);
            z = Mathf.Clamp(z, 0, BOARD_SIZE - 1);

            return new Vector3Int(x, y, z);
        }
    }
}
