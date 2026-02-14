using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using CubicFive.Core;

namespace CubicFive.UI
{
    /// <summary>
    /// Y축 레이어별 가시성 제어 (Slice View / X-Ray 모드)
    /// </summary>
    public class UILayerSlice : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField] private Slider layerSlider;
        [SerializeField] private TextMeshProUGUI layerText;
        [SerializeField] private Toggle showAllToggle;

        [Header("Visual Settings")]
        [SerializeField] private float focusedAlpha = 1.0f;
        [SerializeField] private float unfocusedAlpha = 0.2f;
        [SerializeField] private float transitionSpeed = 5f;

        [Header("Layer Indicators")]
        [SerializeField] private Image[] layerIndicators; // 5개의 레이어 표시 UI

        // 현재 상태
        private int currentLayer = -1; // -1 = 전체 표시
        private bool showAllLayers = true;

        // 돌 오브젝트 관리 (GridVisualizer에서 등록)
        private Dictionary<Vector3Int, GameObject> stoneObjects = new Dictionary<Vector3Int, GameObject>();
        private Dictionary<GameObject, Material> originalMaterials = new Dictionary<GameObject, Material>();

        // 이벤트
        public event Action<int> OnLayerChanged; // -1 = show all, 0-4 = specific layer

        private void Start()
        {
            InitializeUI();
        }

        /// <summary>
        /// UI 초기화
        /// </summary>
        private void InitializeUI()
        {
            // 슬라이더 설정 (0-4: 각 레이어, -1은 토글로 처리)
            if (layerSlider != null)
            {
                layerSlider.minValue = 0;
                layerSlider.maxValue = CoordinateConverter.BOARD_SIZE - 1;
                layerSlider.wholeNumbers = true;
                layerSlider.value = 2; // 중간 레이어
                layerSlider.onValueChanged.AddListener(OnSliderChanged);
            }

            // 전체 표시 토글
            if (showAllToggle != null)
            {
                showAllToggle.isOn = true;
                showAllToggle.onValueChanged.AddListener(OnToggleChanged);
            }

            UpdateLayerText();
        }

        /// <summary>
        /// 슬라이더 값 변경 처리
        /// </summary>
        private void OnSliderChanged(float value)
        {
            if (showAllLayers)
            {
                // 슬라이더 조작 시 자동으로 레이어 모드로 전환
                showAllLayers = false;
                if (showAllToggle != null)
                    showAllToggle.SetIsOnWithoutNotify(false);
            }

            currentLayer = Mathf.RoundToInt(value);
            UpdateLayerText();
            UpdateLayerVisibility();
            UpdateLayerIndicators();
            OnLayerChanged?.Invoke(currentLayer);
        }

        /// <summary>
        /// 전체 표시 토글 처리
        /// </summary>
        private void OnToggleChanged(bool isOn)
        {
            showAllLayers = isOn;

            if (showAllLayers)
            {
                currentLayer = -1;
            }
            else
            {
                currentLayer = Mathf.RoundToInt(layerSlider.value);
            }

            UpdateLayerText();
            UpdateLayerVisibility();
            UpdateLayerIndicators();
            OnLayerChanged?.Invoke(currentLayer);
        }

        /// <summary>
        /// 레이어 텍스트 업데이트
        /// </summary>
        private void UpdateLayerText()
        {
            if (layerText == null)
                return;

            if (showAllLayers)
            {
                layerText.text = "All Layers";
            }
            else
            {
                layerText.text = $"Layer {currentLayer + 1}"; // 1-based 표시
            }
        }

        /// <summary>
        /// 레이어 인디케이터 업데이트
        /// </summary>
        private void UpdateLayerIndicators()
        {
            if (layerIndicators == null || layerIndicators.Length == 0)
                return;

            for (int i = 0; i < layerIndicators.Length && i < CoordinateConverter.BOARD_SIZE; i++)
            {
                if (layerIndicators[i] == null)
                    continue;

                if (showAllLayers)
                {
                    layerIndicators[i].color = new Color(1, 1, 1, focusedAlpha);
                }
                else
                {
                    float alpha = (i == currentLayer) ? focusedAlpha : unfocusedAlpha;
                    layerIndicators[i].color = new Color(1, 1, 1, alpha);
                }
            }
        }

        /// <summary>
        /// 모든 돌의 가시성 업데이트
        /// </summary>
        private void UpdateLayerVisibility()
        {
            foreach (var kvp in stoneObjects)
            {
                Vector3Int coord = kvp.Key;
                GameObject stone = kvp.Value;

                if (stone == null)
                    continue;

                float targetAlpha = GetTargetAlpha(coord.y);
                SetStoneAlpha(stone, targetAlpha);
            }
        }

        /// <summary>
        /// 특정 Y 좌표의 목표 알파값 계산
        /// </summary>
        private float GetTargetAlpha(int y)
        {
            if (showAllLayers)
                return focusedAlpha;

            return (y == currentLayer) ? focusedAlpha : unfocusedAlpha;
        }

        /// <summary>
        /// 돌 오브젝트의 알파값 설정
        /// </summary>
        private void SetStoneAlpha(GameObject stone, float alpha)
        {
            Renderer renderer = stone.GetComponent<Renderer>();
            if (renderer == null)
                return;

            // 원본 머티리얼 저장 (첫 호출 시)
            if (!originalMaterials.ContainsKey(stone))
            {
                originalMaterials[stone] = renderer.material;
            }

            // 알파값 적용
            Color color = renderer.material.color;
            color.a = alpha;
            renderer.material.color = color;
        }

        /// <summary>
        /// 돌 오브젝트 등록 (GridVisualizer에서 호출)
        /// </summary>
        public void RegisterStone(Vector3Int coord, GameObject stone)
        {
            stoneObjects[coord] = stone;

            // 현재 레이어 설정에 맞게 가시성 적용
            float targetAlpha = GetTargetAlpha(coord.y);
            SetStoneAlpha(stone, targetAlpha);
        }

        /// <summary>
        /// 돌 오브젝트 등록 해제
        /// </summary>
        public void UnregisterStone(Vector3Int coord)
        {
            if (stoneObjects.TryGetValue(coord, out GameObject stone))
            {
                originalMaterials.Remove(stone);
                stoneObjects.Remove(coord);
            }
        }

        /// <summary>
        /// 모든 돌 등록 해제 (게임 재시작 시)
        /// </summary>
        public void ClearAllStones()
        {
            stoneObjects.Clear();
            originalMaterials.Clear();
        }

        /// <summary>
        /// 특정 레이어로 이동
        /// </summary>
        public void SetLayer(int layer)
        {
            if (layer < 0 || layer >= CoordinateConverter.BOARD_SIZE)
            {
                // 전체 표시
                showAllLayers = true;
                if (showAllToggle != null)
                    showAllToggle.SetIsOnWithoutNotify(true);
            }
            else
            {
                showAllLayers = false;
                if (showAllToggle != null)
                    showAllToggle.SetIsOnWithoutNotify(false);
                if (layerSlider != null)
                    layerSlider.SetValueWithoutNotify(layer);
            }

            currentLayer = layer;
            UpdateLayerText();
            UpdateLayerVisibility();
            UpdateLayerIndicators();
        }

        /// <summary>
        /// 전체 레이어 표시
        /// </summary>
        public void ShowAllLayers()
        {
            SetLayer(-1);
        }

        /// <summary>
        /// 현재 레이어 가져오기
        /// </summary>
        public int GetCurrentLayer()
        {
            return showAllLayers ? -1 : currentLayer;
        }
    }
}
