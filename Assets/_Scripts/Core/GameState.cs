using System;
using UnityEngine;

namespace CubicFive.Core
{
    /// <summary>
    /// 게임 상태 열거형
    /// </summary>
    public enum GamePhase
    {
        Ready,      // 게임 시작 대기
        Playing,    // 게임 진행 중
        Win,        // 승리 상태
        Draw,       // 무승부
        Paused      // 일시정지
    }

    /// <summary>
    /// 플레이어 구분
    /// </summary>
    public enum PlayerType
    {
        None = 0,
        Black = 1,  // 흑 (선공)
        White = 2   // 백 (후공)
    }

    /// <summary>
    /// 게임 상태 및 턴 관리를 담당하는 FSM
    /// </summary>
    public class GameState : MonoBehaviour
    {
        [Header("Current State")]
        [SerializeField] private GamePhase currentPhase = GamePhase.Ready;
        [SerializeField] private PlayerType currentTurn = PlayerType.Black;
        [SerializeField] private PlayerType winner = PlayerType.None;
        [SerializeField] private int turnCount = 0;

        // 이벤트
        public event Action<GamePhase> OnPhaseChanged;
        public event Action<PlayerType> OnTurnChanged;
        public event Action<PlayerType> OnGameEnd;

        // Properties
        public GamePhase CurrentPhase => currentPhase;
        public PlayerType CurrentTurn => currentTurn;
        public PlayerType Winner => winner;
        public int TurnCount => turnCount;
        public bool IsPlaying => currentPhase == GamePhase.Playing;

        /// <summary>
        /// 게임 초기화 및 시작
        /// </summary>
        public void StartGame()
        {
            currentTurn = PlayerType.Black; // 흑이 선공
            winner = PlayerType.None;
            turnCount = 0;
            SetPhase(GamePhase.Playing);
        }

        /// <summary>
        /// 게임 재시작
        /// </summary>
        public void RestartGame()
        {
            StartGame();
        }

        /// <summary>
        /// 턴 종료 및 교대
        /// </summary>
        public void EndTurn()
        {
            if (currentPhase != GamePhase.Playing)
                return;

            turnCount++;
            currentTurn = (currentTurn == PlayerType.Black) ? PlayerType.White : PlayerType.Black;
            OnTurnChanged?.Invoke(currentTurn);
        }

        /// <summary>
        /// 승리 처리
        /// </summary>
        /// <param name="winnerPlayer">승리한 플레이어</param>
        public void SetWinner(PlayerType winnerPlayer)
        {
            winner = winnerPlayer;
            SetPhase(GamePhase.Win);
            OnGameEnd?.Invoke(winner);
        }

        /// <summary>
        /// 무승부 처리
        /// </summary>
        public void SetDraw()
        {
            winner = PlayerType.None;
            SetPhase(GamePhase.Draw);
            OnGameEnd?.Invoke(PlayerType.None);
        }

        /// <summary>
        /// 게임 일시정지
        /// </summary>
        public void Pause()
        {
            if (currentPhase == GamePhase.Playing)
            {
                SetPhase(GamePhase.Paused);
            }
        }

        /// <summary>
        /// 게임 재개
        /// </summary>
        public void Resume()
        {
            if (currentPhase == GamePhase.Paused)
            {
                SetPhase(GamePhase.Playing);
            }
        }

        /// <summary>
        /// Undo 시 턴 되돌리기
        /// </summary>
        public void UndoTurn()
        {
            if (currentPhase != GamePhase.Playing || turnCount <= 0)
                return;

            turnCount--;
            currentTurn = (currentTurn == PlayerType.Black) ? PlayerType.White : PlayerType.Black;
            OnTurnChanged?.Invoke(currentTurn);
        }

        /// <summary>
        /// 현재 턴의 플레이어 값 (BoardManager용)
        /// </summary>
        public int GetCurrentPlayerValue()
        {
            return (int)currentTurn;
        }

        /// <summary>
        /// 게임 상태 변경
        /// </summary>
        private void SetPhase(GamePhase newPhase)
        {
            if (currentPhase == newPhase)
                return;

            currentPhase = newPhase;
            OnPhaseChanged?.Invoke(currentPhase);
        }

        /// <summary>
        /// 턴 정보 문자열
        /// </summary>
        public string GetTurnText()
        {
            return currentTurn == PlayerType.Black ? "Black's Turn" : "White's Turn";
        }

        /// <summary>
        /// 승자 정보 문자열
        /// </summary>
        public string GetWinnerText()
        {
            if (winner == PlayerType.None)
                return "Draw!";
            return winner == PlayerType.Black ? "Black Wins!" : "White Wins!";
        }
    }
}
