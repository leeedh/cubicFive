using System;
using UnityEngine;
using CubicFive.Core;

namespace CubicFive.Input
{
    /// <summary>
    /// 터치/클릭 입력을 처리하고 그리드 포인트 선택을 관리
    /// 2단계 착수 확인 시스템: 선택 -> 확인
    /// </summary>
    public class InteractionHandler : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Camera mainCamera;
        [SerializeField] private LayerMask gridPointLayer;
        [SerializeField] private GameObject ghostStonePrefab;

        [Header("Settings")]
        [SerializeField] private float cellSpacing = 1.0f;
        [SerializeField] private float maxRayDistance = 100f;
        [SerializeField] private float snapThreshold = 1.2f; // 카메라 거리에 따라 여유있게
        [SerializeField] private bool debugMode = true;

        // 현재 선택 상태
        private Vector3Int? selectedCoord = null;
        private GameObject ghostStone;
        private bool hasSelection => selectedCoord.HasValue;

        // Ghost Stone 애니메이션
        private float pulseTime = 0f;
        private Vector3 ghostStoneBaseScale;
        private Material ghostStoneMaterial;

        // 이벤트
        public event Action<Vector3Int> OnCoordSelected;      // 좌표 선택됨
        public event Action OnSelectionCleared;               // 선택 해제됨
        public event Action<Vector3Int> OnMoveConfirmed;      // 착수 확정됨

        // Properties
        public Vector3Int? SelectedCoord => selectedCoord;
        public bool HasSelection => hasSelection;

        private void Start()
        {
            if (mainCamera == null)
                mainCamera = Camera.main;

            // Ghost Stone 생성 (선택 미리보기용)
            if (ghostStonePrefab != null)
            {
                ghostStone = Instantiate(ghostStonePrefab);
                ghostStone.SetActive(false);
                ghostStoneBaseScale = ghostStone.transform.localScale;
                ghostStoneMaterial = ghostStone.GetComponent<Renderer>()?.material;
            }
            else
            {
                // Ghost Stone 자동 생성
                ghostStone = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                ghostStone.name = "GhostStone_Auto";
                ghostStone.transform.localScale = Vector3.one * 0.4f;
                ghostStoneBaseScale = ghostStone.transform.localScale;

                // 콜라이더 제거 (클릭 방해 방지)
                Collider col = ghostStone.GetComponent<Collider>();
                if (col != null) Destroy(col);

                // 반투명 머티리얼 설정 (URP Transparent)
                Renderer renderer = ghostStone.GetComponent<Renderer>();
                ghostStoneMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit"));

                // Surface Type을 Transparent로 설정
                ghostStoneMaterial.SetFloat("_Surface", 1); // 0 = Opaque, 1 = Transparent
                ghostStoneMaterial.SetFloat("_Blend", 0);   // Alpha blend
                ghostStoneMaterial.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                ghostStoneMaterial.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                ghostStoneMaterial.SetInt("_ZWrite", 0);
                ghostStoneMaterial.renderQueue = 3000;
                ghostStoneMaterial.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");

                ghostStoneMaterial.color = new Color(0, 0.48f, 1f, 0.5f);
                renderer.material = ghostStoneMaterial;

                ghostStone.SetActive(false);

                if (debugMode) Debug.Log("[InteractionHandler] Ghost Stone auto-created");
            }

            if (debugMode) Debug.Log($"[InteractionHandler] Started. Camera: {mainCamera?.name}, CellSpacing: {cellSpacing}, SnapThreshold: {snapThreshold}");
        }

        private void Update()
        {
            // UI 위에서의 클릭은 무시
            if (IsPointerOverUI())
                return;

            HandleSelection();

            // Ghost Stone 펄스 애니메이션
            AnimateGhostStone();
        }

        /// <summary>
        /// Ghost Stone 펄스 애니메이션 (크기 + 투명도 변화)
        /// </summary>
        private void AnimateGhostStone()
        {
            if (ghostStone == null || !ghostStone.activeSelf)
                return;

            pulseTime += Time.deltaTime * 3f; // 애니메이션 속도

            // 크기 펄스 (0.9 ~ 1.1 배)
            float scaleMultiplier = 1f + Mathf.Sin(pulseTime) * 0.1f;
            ghostStone.transform.localScale = ghostStoneBaseScale * scaleMultiplier;

            // 투명도 펄스 (0.3 ~ 0.6)
            if (ghostStoneMaterial != null)
            {
                Color color = ghostStoneMaterial.color;
                color.a = 0.45f + Mathf.Sin(pulseTime) * 0.15f;
                ghostStoneMaterial.color = color;
            }
        }

        /// <summary>
        /// 선택 입력 처리
        /// </summary>
        private void HandleSelection()
        {
            // 클릭/터치 감지
            if (UnityEngine.Input.GetMouseButtonDown(0))
            {
                if (debugMode) Debug.Log("[InteractionHandler] Mouse clicked!");

                Vector3Int? hitCoord = RaycastToGrid();

                if (hitCoord.HasValue)
                {
                    if (debugMode) Debug.Log($"[InteractionHandler] Hit coord: {hitCoord.Value}");

                    if (hasSelection && hitCoord.Value == selectedCoord.Value)
                    {
                        // 같은 위치 재클릭 = 확정
                        if (debugMode) Debug.Log("[InteractionHandler] Same coord - Confirming move");
                        ConfirmMove();
                    }
                    else
                    {
                        // 새로운 위치 선택
                        if (debugMode) Debug.Log($"[InteractionHandler] New coord selected: {hitCoord.Value}");
                        SelectCoord(hitCoord.Value);
                    }
                }
                else
                {
                    if (debugMode) Debug.Log("[InteractionHandler] No coord hit - clearing selection");
                    // 빈 공간 클릭 = 선택 해제
                    ClearSelection();
                }
            }
        }

        /// <summary>
        /// 레이캐스트로 그리드 좌표 찾기
        /// </summary>
        private Vector3Int? RaycastToGrid()
        {
            Ray ray = mainCamera.ScreenPointToRay(UnityEngine.Input.mousePosition);

            if (debugMode) Debug.Log($"[InteractionHandler] Ray origin: {ray.origin}, direction: {ray.direction}");

            // 방법 1: GridPointMarker 콜라이더로 직접 감지
            if (Physics.Raycast(ray, out RaycastHit hit, maxRayDistance))
            {
                // GridPointMarker 컴포넌트 확인
                GridPointMarker marker = hit.collider.GetComponent<GridPointMarker>();
                if (marker != null)
                {
                    if (debugMode) Debug.Log($"[InteractionHandler] Hit GridPointMarker at {marker.GridCoord}");
                    return marker.GridCoord;
                }

                // 레이어 마스크로 필터링 (기존 방식)
                if (gridPointLayer.value != 0 && ((1 << hit.collider.gameObject.layer) & gridPointLayer.value) != 0)
                {
                    Vector3Int coord = CoordinateConverter.WorldToGrid(hit.point, cellSpacing);
                    if (debugMode) Debug.Log($"[InteractionHandler] Raycast hit collider at {hit.point}, grid: {coord}");
                    return coord;
                }

                if (debugMode) Debug.Log($"[InteractionHandler] Hit {hit.collider.name} but no GridPointMarker");
            }

            // 방법 2: 수학적 계산 (콜라이더 없이)
            Vector3Int? closestCoord = FindClosestGridPoint(ray);

            if (debugMode)
            {
                if (closestCoord.HasValue)
                    Debug.Log($"[InteractionHandler] FindClosestGridPoint found: {closestCoord.Value}");
                else
                    Debug.Log("[InteractionHandler] FindClosestGridPoint found nothing within threshold");
            }

            return closestCoord;
        }

        /// <summary>
        /// 레이와 가장 가까운 그리드 포인트 찾기 (Smart Snapping)
        /// </summary>
        private Vector3Int? FindClosestGridPoint(Ray ray)
        {
            float minDistance = float.MaxValue;
            Vector3Int? closest = null;
            float debugClosestDist = float.MaxValue;
            Vector3Int debugClosestCoord = Vector3Int.zero;

            // 모든 그리드 포인트를 순회 (125개)
            for (int x = 0; x < CoordinateConverter.BOARD_SIZE; x++)
            {
                for (int y = 0; y < CoordinateConverter.BOARD_SIZE; y++)
                {
                    for (int z = 0; z < CoordinateConverter.BOARD_SIZE; z++)
                    {
                        Vector3Int gridCoord = new Vector3Int(x, y, z);
                        Vector3 worldPos = CoordinateConverter.GridToWorld(gridCoord, cellSpacing);

                        // 레이에서 해당 점까지의 최단 거리 계산
                        float distance = DistanceFromRay(ray, worldPos);

                        // 디버그용 - 가장 가까운 포인트 추적
                        if (distance < debugClosestDist)
                        {
                            debugClosestDist = distance;
                            debugClosestCoord = gridCoord;
                        }

                        if (distance < minDistance && distance < snapThreshold)
                        {
                            minDistance = distance;
                            closest = gridCoord;
                        }
                    }
                }
            }

            if (debugMode && closest == null)
            {
                Debug.Log($"[InteractionHandler] Closest point was {debugClosestCoord} at distance {debugClosestDist:F3}, but threshold is {snapThreshold}");
            }

            return closest;
        }

        /// <summary>
        /// 레이에서 점까지의 최단 거리 계산
        /// </summary>
        private float DistanceFromRay(Ray ray, Vector3 point)
        {
            Vector3 rayToPoint = point - ray.origin;
            float dot = Vector3.Dot(rayToPoint, ray.direction);

            // 카메라 뒤의 점은 무시
            if (dot < 0)
                return float.MaxValue;

            Vector3 closestPointOnRay = ray.origin + ray.direction * dot;
            return Vector3.Distance(closestPointOnRay, point);
        }

        /// <summary>
        /// 좌표 선택
        /// </summary>
        public void SelectCoord(Vector3Int coord)
        {
            if (!CoordinateConverter.IsValidCoord(coord))
                return;

            selectedCoord = coord;
            UpdateGhostStone();
            OnCoordSelected?.Invoke(coord);
        }

        /// <summary>
        /// 선택 해제
        /// </summary>
        public void ClearSelection()
        {
            if (!hasSelection)
                return;

            selectedCoord = null;
            HideGhostStone();
            OnSelectionCleared?.Invoke();
        }

        /// <summary>
        /// 착수 확정 (Confirm 버튼 또는 더블클릭)
        /// </summary>
        public void ConfirmMove()
        {
            if (!hasSelection)
                return;

            Vector3Int coord = selectedCoord.Value;
            ClearSelection();
            OnMoveConfirmed?.Invoke(coord);
        }

        /// <summary>
        /// Ghost Stone 위치 업데이트
        /// </summary>
        private void UpdateGhostStone()
        {
            if (ghostStone == null || !hasSelection)
                return;

            Vector3 worldPos = CoordinateConverter.GridToWorld(selectedCoord.Value, cellSpacing);
            ghostStone.transform.position = worldPos;
            ghostStone.SetActive(true);
        }

        /// <summary>
        /// Ghost Stone 숨기기
        /// </summary>
        private void HideGhostStone()
        {
            if (ghostStone != null)
                ghostStone.SetActive(false);
        }

        /// <summary>
        /// Ghost Stone 색상 설정 (현재 플레이어에 따라)
        /// </summary>
        public void SetGhostStoneColor(Color color)
        {
            if (ghostStoneMaterial == null)
                return;

            // 반투명 처리 (애니메이션에서 alpha 조절)
            color.a = 0.5f;
            ghostStoneMaterial.color = color;
        }

        /// <summary>
        /// UI 위에 포인터가 있는지 확인
        /// </summary>
        private bool IsPointerOverUI()
        {
            // Unity UI EventSystem 사용
            if (UnityEngine.EventSystems.EventSystem.current != null)
            {
                return UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject();
            }
            return false;
        }

        /// <summary>
        /// 셀 간격 설정
        /// </summary>
        public void SetCellSpacing(float spacing)
        {
            cellSpacing = spacing;
        }

        private void OnDestroy()
        {
            if (ghostStone != null)
                Destroy(ghostStone);
        }
    }
}
