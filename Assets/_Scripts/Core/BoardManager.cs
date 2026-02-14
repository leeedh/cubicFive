using System;
using System.Collections.Generic;
using UnityEngine;

namespace CubicFive.Core
{
    /// <summary>
    /// 5x5x5 보드의 상태 관리 및 승리 판정을 담당
    /// </summary>
    public class BoardManager : MonoBehaviour
    {
        // 보드 상태: 0 = 빈칸, 1 = 흑(Black), 2 = 백(White)
        private int[] boardState = new int[CoordinateConverter.TOTAL_CELLS];

        // 착수 기록 (Undo용)
        private Stack<MoveRecord> moveHistory = new Stack<MoveRecord>();

        // 13개 방향 벡터 (양방향 검사용)
        private static readonly Vector3Int[] directions = new Vector3Int[]
        {
            // 축 방향 (3개)
            new Vector3Int(1, 0, 0),   // X축
            new Vector3Int(0, 1, 0),   // Y축 (높이)
            new Vector3Int(0, 0, 1),   // Z축

            // XY 평면 대각선 (2개)
            new Vector3Int(1, 1, 0),
            new Vector3Int(1, -1, 0),

            // XZ 평면 대각선 (2개)
            new Vector3Int(1, 0, 1),
            new Vector3Int(1, 0, -1),

            // YZ 평면 대각선 (2개)
            new Vector3Int(0, 1, 1),
            new Vector3Int(0, 1, -1),

            // 공간 대각선 (4개)
            new Vector3Int(1, 1, 1),
            new Vector3Int(1, 1, -1),
            new Vector3Int(1, -1, 1),
            new Vector3Int(-1, 1, 1)
        };

        // 이벤트
        public event Action<Vector3Int, int> OnStonePlaced;
        public event Action<Vector3Int> OnStoneRemoved;
        public event Action<int, List<Vector3Int>> OnWin; // playerValue, winningLine

        /// <summary>
        /// 보드 초기화
        /// </summary>
        public void Initialize()
        {
            Array.Clear(boardState, 0, boardState.Length);
            moveHistory.Clear();
        }

        /// <summary>
        /// 특정 좌표의 상태 조회
        /// </summary>
        public int GetCell(int x, int y, int z)
        {
            if (!CoordinateConverter.IsValidCoord(x, y, z))
                return -1;
            return boardState[CoordinateConverter.ToIndex(x, y, z)];
        }

        public int GetCell(Vector3Int coord)
        {
            return GetCell(coord.x, coord.y, coord.z);
        }

        /// <summary>
        /// 특정 좌표가 비어있는지 확인
        /// </summary>
        public bool IsEmpty(Vector3Int coord)
        {
            return GetCell(coord) == 0;
        }

        /// <summary>
        /// 돌 배치 시도
        /// </summary>
        /// <param name="coord">좌표</param>
        /// <param name="playerValue">1(흑) 또는 2(백)</param>
        /// <returns>배치 성공 여부</returns>
        public bool TryPlaceStone(Vector3Int coord, int playerValue)
        {
            if (!CoordinateConverter.IsValidCoord(coord))
                return false;

            if (!IsEmpty(coord))
                return false;

            int index = CoordinateConverter.ToIndex(coord);
            boardState[index] = playerValue;

            // 기록 저장
            moveHistory.Push(new MoveRecord(coord, playerValue));

            OnStonePlaced?.Invoke(coord, playerValue);

            return true;
        }

        /// <summary>
        /// 마지막 수 되돌리기
        /// </summary>
        /// <returns>되돌린 수의 좌표, 없으면 null</returns>
        public Vector3Int? Undo()
        {
            if (moveHistory.Count == 0)
                return null;

            MoveRecord lastMove = moveHistory.Pop();
            int index = CoordinateConverter.ToIndex(lastMove.Coord);
            boardState[index] = 0;

            OnStoneRemoved?.Invoke(lastMove.Coord);

            return lastMove.Coord;
        }

        /// <summary>
        /// 승리 여부 확인 (마지막 착수 위치 기준)
        /// </summary>
        /// <param name="lastCoord">마지막 착수 좌표</param>
        /// <param name="playerValue">플레이어 값 (1 또는 2)</param>
        /// <returns>승리 시 true</returns>
        public bool CheckWin(Vector3Int lastCoord, int playerValue)
        {
            List<Vector3Int> winningLine = GetWinningLine(lastCoord, playerValue);
            if (winningLine != null)
            {
                OnWin?.Invoke(playerValue, winningLine);
                return true;
            }
            return false;
        }

        /// <summary>
        /// 승리 라인 반환 (5개 이상 연속된 돌의 좌표 리스트)
        /// </summary>
        public List<Vector3Int> GetWinningLine(Vector3Int lastCoord, int playerValue)
        {
            foreach (var dir in directions)
            {
                List<Vector3Int> line = GetContinuousLine(lastCoord, dir, playerValue);
                if (line.Count >= 5)
                {
                    return line;
                }
            }
            return null;
        }

        /// <summary>
        /// 특정 방향으로 연속된 돌의 좌표 리스트 반환
        /// </summary>
        private List<Vector3Int> GetContinuousLine(Vector3Int start, Vector3Int direction, int playerValue)
        {
            List<Vector3Int> line = new List<Vector3Int> { start };

            // 양방향 탐색 (정방향)
            for (int i = 1; i < 5; i++)
            {
                Vector3Int checkPos = start + direction * i;
                if (!CoordinateConverter.IsValidCoord(checkPos))
                    break;
                if (GetCell(checkPos) != playerValue)
                    break;
                line.Add(checkPos);
            }

            // 역방향
            for (int i = 1; i < 5; i++)
            {
                Vector3Int checkPos = start - direction * i;
                if (!CoordinateConverter.IsValidCoord(checkPos))
                    break;
                if (GetCell(checkPos) != playerValue)
                    break;
                line.Add(checkPos);
            }

            return line;
        }

        /// <summary>
        /// 보드가 가득 찼는지 확인 (무승부 판정용)
        /// </summary>
        public bool IsBoardFull()
        {
            foreach (int cell in boardState)
            {
                if (cell == 0)
                    return false;
            }
            return true;
        }

        /// <summary>
        /// 현재 착수된 돌 개수
        /// </summary>
        public int GetStoneCount()
        {
            return moveHistory.Count;
        }

        /// <summary>
        /// 보드 상태 배열 복사본 반환 (외부 참조용)
        /// </summary>
        public int[] GetBoardStateCopy()
        {
            int[] copy = new int[boardState.Length];
            Array.Copy(boardState, copy, boardState.Length);
            return copy;
        }

        /// <summary>
        /// 착수 기록 구조체
        /// </summary>
        private struct MoveRecord
        {
            public Vector3Int Coord;
            public int PlayerValue;

            public MoveRecord(Vector3Int coord, int playerValue)
            {
                Coord = coord;
                PlayerValue = playerValue;
            }
        }
    }
}
