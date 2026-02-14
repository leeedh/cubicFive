using UnityEngine;
using UnityEngine.UI;
using TMPro;
using CubicFive.Core;

namespace CubicFive.UI
{
    /// <summary>
    /// 게임 HUD 관리 (턴 표시, 좌표 표시, 버튼 등)
    /// </summary>
    public class HUDManager : MonoBehaviour
    {
        [Header("Turn Display")]
        [SerializeField] private TextMeshProUGUI turnText;
        [SerializeField] private Image turnIndicator;
        [SerializeField] private Color blackColor = new Color(0.11f, 0.11f, 0.12f); // #1C1C1E
        [SerializeField] private Color whiteColor = Color.white;

        [Header("Coordinate Display")]
        [SerializeField] private TextMeshProUGUI coordText;
        [SerializeField] private GameObject coordPanel;

        [Header("Buttons")]
        [SerializeField] private Button confirmButton;
        [SerializeField] private Button undoButton;
        [SerializeField] private Button resetViewButton;
        [SerializeField] private Button restartButton;

        [Header("Game End Panel")]
        [SerializeField] private GameObject gameEndPanel;
        [SerializeField] private TextMeshProUGUI winnerText;

        [Header("Turn Count")]
        [SerializeField] private TextMeshProUGUI turnCountText;

        // 이벤트 연결용
        public Button ConfirmButton => confirmButton;
        public Button UndoButton => undoButton;
        public Button ResetViewButton => resetViewButton;
        public Button RestartButton => restartButton;

        private void Start()
        {
            // 초기 상태
            HideCoordPanel();
            HideGameEndPanel();
            SetConfirmButtonInteractable(false);
        }

        /// <summary>
        /// 턴 표시 업데이트
        /// </summary>
        public void UpdateTurnDisplay(PlayerType currentTurn)
        {
            if (turnText != null)
            {
                turnText.text = currentTurn == PlayerType.Black ? "Black's Turn" : "White's Turn";
            }

            if (turnIndicator != null)
            {
                turnIndicator.color = currentTurn == PlayerType.Black ? blackColor : whiteColor;
            }
        }

        /// <summary>
        /// 선택된 좌표 표시
        /// </summary>
        public void ShowCoord(Vector3Int coord)
        {
            if (coordPanel != null)
                coordPanel.SetActive(true);

            if (coordText != null)
            {
                coordText.text = $"X:{coord.x}  Y:{coord.y}  Z:{coord.z}";
            }

            SetConfirmButtonInteractable(true);
        }

        /// <summary>
        /// 좌표 패널 숨기기
        /// </summary>
        public void HideCoordPanel()
        {
            if (coordPanel != null)
                coordPanel.SetActive(false);

            if (coordText != null)
                coordText.text = "";

            SetConfirmButtonInteractable(false);
        }

        /// <summary>
        /// Confirm 버튼 활성화/비활성화
        /// </summary>
        public void SetConfirmButtonInteractable(bool interactable)
        {
            if (confirmButton != null)
                confirmButton.interactable = interactable;
        }

        /// <summary>
        /// Undo 버튼 활성화/비활성화
        /// </summary>
        public void SetUndoButtonInteractable(bool interactable)
        {
            if (undoButton != null)
                undoButton.interactable = interactable;
        }

        /// <summary>
        /// 턴 카운트 업데이트
        /// </summary>
        public void UpdateTurnCount(int count)
        {
            if (turnCountText != null)
            {
                turnCountText.text = $"Turn: {count}";
            }
        }

        /// <summary>
        /// 게임 종료 패널 표시
        /// </summary>
        public void ShowGameEndPanel(PlayerType winner)
        {
            if (gameEndPanel != null)
                gameEndPanel.SetActive(true);

            if (winnerText != null)
            {
                if (winner == PlayerType.None)
                {
                    winnerText.text = "Draw!";
                    winnerText.color = Color.gray;
                }
                else
                {
                    winnerText.text = winner == PlayerType.Black ? "Black Wins!" : "White Wins!";
                    winnerText.color = winner == PlayerType.Black ? blackColor : Color.gray;
                }
            }

            // 게임 중 버튼들 비활성화
            SetConfirmButtonInteractable(false);
            SetUndoButtonInteractable(false);
        }

        /// <summary>
        /// 게임 종료 패널 숨기기
        /// </summary>
        public void HideGameEndPanel()
        {
            if (gameEndPanel != null)
                gameEndPanel.SetActive(false);
        }

        /// <summary>
        /// 모든 UI 리셋 (게임 재시작 시)
        /// </summary>
        public void ResetUI()
        {
            HideCoordPanel();
            HideGameEndPanel();
            UpdateTurnDisplay(PlayerType.Black);
            UpdateTurnCount(0);
            SetUndoButtonInteractable(false);
        }
    }
}
