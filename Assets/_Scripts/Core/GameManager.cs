using System.Collections.Generic;
using UnityEngine;
using CubicFive.Input;
using CubicFive.UI;

namespace CubicFive.Core
{
    /// <summary>
    /// 게임 전체를 관리하는 메인 컨트롤러
    /// 모든 컴포넌트를 연결하고 게임 로직을 조율
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        [Header("Core Components")]
        [SerializeField] private BoardManager boardManager;
        [SerializeField] private GameState gameState;
        [SerializeField] private GridVisualizer gridVisualizer;

        [Header("Input Components")]
        [SerializeField] private InteractionHandler interactionHandler;
        [SerializeField] private CameraController cameraController;

        [Header("UI Components")]
        [SerializeField] private HUDManager hudManager;
        [SerializeField] private UILayerSlice layerSlice;

        [Header("Settings")]
        [SerializeField] private bool autoStartGame = true;

        // 싱글톤 (선택적)
        public static GameManager Instance { get; private set; }

        private void Awake()
        {
            // 싱글톤 설정
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            // 컴포넌트 자동 찾기
            FindComponents();
        }

        private void Start()
        {
            // 이벤트 연결
            SubscribeEvents();

            // 게임 자동 시작
            if (autoStartGame)
            {
                StartNewGame();
            }
        }

        /// <summary>
        /// 컴포넌트 자동 찾기
        /// </summary>
        private void FindComponents()
        {
            if (boardManager == null)
                boardManager = GetComponentInChildren<BoardManager>();
            if (gameState == null)
                gameState = GetComponentInChildren<GameState>();
            if (gridVisualizer == null)
                gridVisualizer = FindAnyObjectByType<GridVisualizer>();
            if (interactionHandler == null)
                interactionHandler = FindAnyObjectByType<InteractionHandler>();
            if (cameraController == null)
                cameraController = FindAnyObjectByType<CameraController>();
            if (hudManager == null)
                hudManager = FindAnyObjectByType<HUDManager>();
            if (layerSlice == null)
                layerSlice = FindAnyObjectByType<UILayerSlice>();

            // BoardManager가 없으면 생성
            if (boardManager == null)
            {
                boardManager = gameObject.AddComponent<BoardManager>();
            }

            // GameState가 없으면 생성
            if (gameState == null)
            {
                gameState = gameObject.AddComponent<GameState>();
            }
        }

        /// <summary>
        /// 이벤트 구독
        /// </summary>
        private void SubscribeEvents()
        {
            // BoardManager 이벤트
            if (boardManager != null)
            {
                boardManager.OnStonePlaced += OnStonePlaced;
                boardManager.OnStoneRemoved += OnStoneRemoved;
                boardManager.OnWin += OnWin;
            }

            // GameState 이벤트
            if (gameState != null)
            {
                gameState.OnPhaseChanged += OnPhaseChanged;
                gameState.OnTurnChanged += OnTurnChanged;
                gameState.OnGameEnd += OnGameEnd;
            }

            // InteractionHandler 이벤트
            if (interactionHandler != null)
            {
                interactionHandler.OnCoordSelected += OnCoordSelected;
                interactionHandler.OnSelectionCleared += OnSelectionCleared;
                interactionHandler.OnMoveConfirmed += OnMoveConfirmed;

                // 셀 간격 설정
                if (gridVisualizer != null)
                {
                    interactionHandler.SetCellSpacing(gridVisualizer.GetCellSpacing());
                }
            }

            // HUD 버튼 이벤트
            if (hudManager != null)
            {
                if (hudManager.ConfirmButton != null)
                    hudManager.ConfirmButton.onClick.AddListener(OnConfirmButtonClicked);
                if (hudManager.UndoButton != null)
                    hudManager.UndoButton.onClick.AddListener(OnUndoButtonClicked);
                if (hudManager.ResetViewButton != null)
                    hudManager.ResetViewButton.onClick.AddListener(OnResetViewButtonClicked);
                if (hudManager.RestartButton != null)
                    hudManager.RestartButton.onClick.AddListener(OnRestartButtonClicked);
            }
        }

        /// <summary>
        /// 새 게임 시작
        /// </summary>
        public void StartNewGame()
        {
            // 보드 초기화
            boardManager?.Initialize();

            // 시각화 초기화
            gridVisualizer?.ClearAllStones();

            // UI 초기화
            hudManager?.ResetUI();

            // 레이어 슬라이스 초기화
            layerSlice?.ShowAllLayers();

            // 게임 상태 시작
            gameState?.StartGame();

            Debug.Log("New game started!");
        }

        #region BoardManager Events

        private void OnStonePlaced(Vector3Int coord, int playerValue)
        {
            // 시각화
            gridVisualizer?.PlaceStone(coord, playerValue);

            // 승리 체크
            if (boardManager.CheckWin(coord, playerValue))
            {
                // 승리 처리는 OnWin에서
                return;
            }

            // 무승부 체크
            if (boardManager.IsBoardFull())
            {
                gameState?.SetDraw();
                return;
            }

            // 턴 종료
            gameState?.EndTurn();

            // Undo 버튼 활성화
            hudManager?.SetUndoButtonInteractable(true);
        }

        private void OnStoneRemoved(Vector3Int coord)
        {
            gridVisualizer?.RemoveStone(coord);
        }

        private void OnWin(int playerValue, List<Vector3Int> winningLine)
        {
            PlayerType winner = (PlayerType)playerValue;
            gameState?.SetWinner(winner);

            // 승리 라인 표시
            gridVisualizer?.ShowWinLine(winningLine);

            Debug.Log($"{winner} wins with line: {string.Join(", ", winningLine)}");
        }

        #endregion

        #region GameState Events

        private void OnPhaseChanged(GamePhase phase)
        {
            Debug.Log($"Game phase changed to: {phase}");
        }

        private void OnTurnChanged(PlayerType currentTurn)
        {
            // HUD 업데이트
            hudManager?.UpdateTurnDisplay(currentTurn);
            hudManager?.UpdateTurnCount(gameState.TurnCount);

            // Ghost Stone 색상 업데이트
            Color ghostColor = currentTurn == PlayerType.Black ?
                new Color(0.11f, 0.11f, 0.12f) : Color.white;
            interactionHandler?.SetGhostStoneColor(ghostColor);
        }

        private void OnGameEnd(PlayerType winner)
        {
            hudManager?.ShowGameEndPanel(winner);
        }

        #endregion

        #region InteractionHandler Events

        private void OnCoordSelected(Vector3Int coord)
        {
            // 게임 진행 중이 아니면 무시
            if (gameState == null || !gameState.IsPlaying)
                return;

            // 이미 돌이 있는 위치면 무시
            if (boardManager != null && !boardManager.IsEmpty(coord))
            {
                interactionHandler?.ClearSelection();
                return;
            }

            // HUD에 좌표 표시
            hudManager?.ShowCoord(coord);
        }

        private void OnSelectionCleared()
        {
            hudManager?.HideCoordPanel();
        }

        private void OnMoveConfirmed(Vector3Int coord)
        {
            // 게임 진행 중이 아니면 무시
            if (gameState == null || !gameState.IsPlaying)
                return;

            // 돌 배치 시도
            int playerValue = gameState.GetCurrentPlayerValue();
            boardManager?.TryPlaceStone(coord, playerValue);

            // 좌표 패널 숨기기
            hudManager?.HideCoordPanel();
        }

        #endregion

        #region UI Button Events

        private void OnConfirmButtonClicked()
        {
            interactionHandler?.ConfirmMove();
        }

        private void OnUndoButtonClicked()
        {
            if (gameState == null || !gameState.IsPlaying)
                return;

            Vector3Int? undoneCoord = boardManager?.Undo();
            if (undoneCoord.HasValue)
            {
                gameState.UndoTurn();

                // 돌이 없으면 Undo 버튼 비활성화
                if (boardManager.GetStoneCount() == 0)
                {
                    hudManager?.SetUndoButtonInteractable(false);
                }
            }
        }

        private void OnResetViewButtonClicked()
        {
            cameraController?.ResetView();
        }

        private void OnRestartButtonClicked()
        {
            StartNewGame();
        }

        #endregion

        private void OnDestroy()
        {
            // 이벤트 구독 해제
            if (boardManager != null)
            {
                boardManager.OnStonePlaced -= OnStonePlaced;
                boardManager.OnStoneRemoved -= OnStoneRemoved;
                boardManager.OnWin -= OnWin;
            }

            if (gameState != null)
            {
                gameState.OnPhaseChanged -= OnPhaseChanged;
                gameState.OnTurnChanged -= OnTurnChanged;
                gameState.OnGameEnd -= OnGameEnd;
            }

            if (interactionHandler != null)
            {
                interactionHandler.OnCoordSelected -= OnCoordSelected;
                interactionHandler.OnSelectionCleared -= OnSelectionCleared;
                interactionHandler.OnMoveConfirmed -= OnMoveConfirmed;
            }
        }
    }
}
