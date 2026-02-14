using System.Collections.Generic;
using UnityEngine;
using CubicFive.UI;

namespace CubicFive.Core
{
    /// <summary>
    /// 5x5x5 그리드 시각화 및 돌 오브젝트 관리
    /// </summary>
    public class GridVisualizer : MonoBehaviour
    {
        [Header("Grid Settings")]
        [SerializeField] private float cellSpacing = 1.0f;
        [SerializeField] private Color gridColor = new Color(0.78f, 0.78f, 0.8f, 0.25f); // 반투명 Silver Gray
        [SerializeField] private float gridLineWidth = 0.02f;

        [Header("Stone Prefabs")]
        [SerializeField] private GameObject blackStonePrefab;
        [SerializeField] private GameObject whiteStonePrefab;

        [Header("Materials")]
        [SerializeField] private Material blackStoneMaterial;
        [SerializeField] private Material whiteStoneMaterial;
        [SerializeField] private Material gridLineMaterial;

        [Header("Win Effect")]
        [SerializeField] private Material winLineMaterial;
        [SerializeField] private float winLineWidth = 0.1f;
        [SerializeField] private Color winLineColor = new Color(0, 0.48f, 1f); // #007AFF Electric Blue

        [Header("Grid Points")]
        [SerializeField] private bool createClickablePoints = true;
        [SerializeField] private float pointColliderRadius = 0.15f;
        [SerializeField] private LayerMask gridPointLayerMask;

        [Header("Grid Point Visuals")]
        [SerializeField] private bool showPointMarkers = true;
        [SerializeField] private float pointMarkerSize = 0.06f;
        [SerializeField] private Color pointMarkerColor = new Color(0.5f, 0.5f, 0.55f, 0.6f);

        [Header("Reference Points (화점 - 기준점)")]
        [SerializeField] private bool showReferencePoints = true;
        [SerializeField] private float referencePointSize = 0.15f;
        [SerializeField] private Color referencePointColor = new Color(0.2f, 0.2f, 0.25f, 0.9f);

        [Header("References")]
        [SerializeField] private UILayerSlice layerSlice;

        // 생성된 돌 오브젝트 관리
        private Dictionary<Vector3Int, GameObject> stones = new Dictionary<Vector3Int, GameObject>();

        // 그리드 라인 오브젝트
        private List<GameObject> gridLines = new List<GameObject>();

        // 그리드 포인트 오브젝트 (클릭용)
        private List<GameObject> gridPoints = new List<GameObject>();

        // 그리드 포인트 시각적 마커
        private Dictionary<Vector3Int, GameObject> pointMarkers = new Dictionary<Vector3Int, GameObject>();
        private Material pointMarkerMaterial;
        private Material referencePointMaterial;

        // 승리 라인 오브젝트
        private GameObject winLineObject;

        // GridPoint 레이어 인덱스
        private int gridPointLayer = 0;

        private void Awake()
        {
            CreateDefaultPrefabs();
        }

        private void Start()
        {
            // GridPoint 레이어 찾기 또는 기본값 사용
            gridPointLayer = LayerMask.NameToLayer("GridPoint");
            if (gridPointLayer == -1)
            {
                gridPointLayer = 0; // Default layer
                Debug.LogWarning("[GridVisualizer] 'GridPoint' layer not found. Using Default layer. Create a 'GridPoint' layer for better raycast performance.");
            }

            GenerateGrid();
        }

        /// <summary>
        /// 기본 프리팹 생성 (프리팹이 없는 경우)
        /// </summary>
        private void CreateDefaultPrefabs()
        {
            // Black Stone
            if (blackStonePrefab == null)
            {
                blackStonePrefab = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                blackStonePrefab.transform.localScale = Vector3.one * 0.4f;
                blackStonePrefab.name = "BlackStone_Default";
                blackStonePrefab.SetActive(false);

                Renderer renderer = blackStonePrefab.GetComponent<Renderer>();
                if (blackStoneMaterial != null)
                    renderer.material = blackStoneMaterial;
                else
                    renderer.material.color = new Color(0.11f, 0.11f, 0.12f); // #1C1C1E Obsidian
            }

            // White Stone
            if (whiteStonePrefab == null)
            {
                whiteStonePrefab = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                whiteStonePrefab.transform.localScale = Vector3.one * 0.4f;
                whiteStonePrefab.name = "WhiteStone_Default";
                whiteStonePrefab.SetActive(false);

                Renderer renderer = whiteStonePrefab.GetComponent<Renderer>();
                if (whiteStoneMaterial != null)
                    renderer.material = whiteStoneMaterial;
                else
                    renderer.material.color = Color.white;
            }
        }

        /// <summary>
        /// 5x5x5 그리드 생성
        /// </summary>
        public void GenerateGrid()
        {
            ClearGrid();

            // X축 방향 라인 (Y, Z 평면에서)
            for (int y = 0; y < CoordinateConverter.BOARD_SIZE; y++)
            {
                for (int z = 0; z < CoordinateConverter.BOARD_SIZE; z++)
                {
                    Vector3 start = CoordinateConverter.GridToWorld(new Vector3Int(0, y, z), cellSpacing);
                    Vector3 end = CoordinateConverter.GridToWorld(new Vector3Int(CoordinateConverter.BOARD_SIZE - 1, y, z), cellSpacing);
                    CreateGridLine(start, end);
                }
            }

            // Y축 방향 라인 (X, Z 평면에서)
            for (int x = 0; x < CoordinateConverter.BOARD_SIZE; x++)
            {
                for (int z = 0; z < CoordinateConverter.BOARD_SIZE; z++)
                {
                    Vector3 start = CoordinateConverter.GridToWorld(new Vector3Int(x, 0, z), cellSpacing);
                    Vector3 end = CoordinateConverter.GridToWorld(new Vector3Int(x, CoordinateConverter.BOARD_SIZE - 1, z), cellSpacing);
                    CreateGridLine(start, end);
                }
            }

            // Z축 방향 라인 (X, Y 평면에서)
            for (int x = 0; x < CoordinateConverter.BOARD_SIZE; x++)
            {
                for (int y = 0; y < CoordinateConverter.BOARD_SIZE; y++)
                {
                    Vector3 start = CoordinateConverter.GridToWorld(new Vector3Int(x, y, 0), cellSpacing);
                    Vector3 end = CoordinateConverter.GridToWorld(new Vector3Int(x, y, CoordinateConverter.BOARD_SIZE - 1), cellSpacing);
                    CreateGridLine(start, end);
                }
            }

            // 클릭 가능한 그리드 포인트 생성
            if (createClickablePoints)
            {
                GenerateGridPoints();
            }

            Debug.Log($"[GridVisualizer] Grid generated with {gridLines.Count} lines and {gridPoints.Count} clickable points");
        }

        /// <summary>
        /// 클릭 가능한 그리드 포인트 생성 (125개)
        /// </summary>
        private void GenerateGridPoints()
        {
            ClearGridPoints();
            CreatePointMarkerMaterial();

            for (int x = 0; x < CoordinateConverter.BOARD_SIZE; x++)
            {
                for (int y = 0; y < CoordinateConverter.BOARD_SIZE; y++)
                {
                    for (int z = 0; z < CoordinateConverter.BOARD_SIZE; z++)
                    {
                        Vector3Int gridCoord = new Vector3Int(x, y, z);
                        Vector3 worldPos = CoordinateConverter.GridToWorld(gridCoord, cellSpacing);

                        GameObject pointObj = new GameObject($"GridPoint_{x}_{y}_{z}");
                        pointObj.transform.SetParent(transform);
                        pointObj.transform.position = worldPos;
                        pointObj.layer = gridPointLayer;

                        // Sphere Collider 추가 (보이지 않는 클릭 영역)
                        SphereCollider collider = pointObj.AddComponent<SphereCollider>();
                        collider.radius = pointColliderRadius;

                        // GridPointMarker 컴포넌트 추가 (좌표 저장용)
                        GridPointMarker marker = pointObj.AddComponent<GridPointMarker>();
                        marker.GridCoord = gridCoord;

                        gridPoints.Add(pointObj);

                        // 시각적 마커 생성 (화점)
                        if (showPointMarkers)
                        {
                            CreatePointMarker(gridCoord, worldPos);
                        }
                    }
                }
            }
        }

        /// <summary>
        /// 포인트 마커용 머티리얼 생성
        /// </summary>
        private void CreatePointMarkerMaterial()
        {
            // 일반 포인트 마커 머티리얼
            if (pointMarkerMaterial == null)
            {
                pointMarkerMaterial = CreateTransparentMaterial(pointMarkerColor);
            }

            // 기준점(화점) 머티리얼
            if (referencePointMaterial == null)
            {
                referencePointMaterial = CreateTransparentMaterial(referencePointColor);
            }
        }

        /// <summary>
        /// 반투명 머티리얼 생성 헬퍼
        /// </summary>
        private Material CreateTransparentMaterial(Color color)
        {
            Material mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));

            mat.SetFloat("_Surface", 1);
            mat.SetFloat("_Blend", 0);
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite", 0);
            mat.renderQueue = 3000;
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");

            mat.color = color;
            return mat;
        }

        /// <summary>
        /// 기준점(화점) 여부 확인
        /// 7x7x7 보드 기준: x, y, z 각각 1, 3, 5인 좌표들
        /// 총 3x3x3 = 27개의 화점
        /// </summary>
        private bool IsReferencePoint(Vector3Int coord)
        {
            // 1, 3, 5 좌표인지 확인
            bool isRefX = (coord.x == 1 || coord.x == 3 || coord.x == 5);
            bool isRefY = (coord.y == 1 || coord.y == 3 || coord.y == 5);
            bool isRefZ = (coord.z == 1 || coord.z == 3 || coord.z == 5);

            return isRefX && isRefY && isRefZ;
        }

        /// <summary>
        /// 개별 포인트 마커 생성
        /// </summary>
        private void CreatePointMarker(Vector3Int gridCoord, Vector3 worldPos)
        {
            bool isReference = showReferencePoints && IsReferencePoint(gridCoord);
            float size = isReference ? referencePointSize : pointMarkerSize;
            Material mat = isReference ? referencePointMaterial : pointMarkerMaterial;

            GameObject markerObj = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            markerObj.name = isReference ?
                $"ReferencePoint_{gridCoord.x}_{gridCoord.y}_{gridCoord.z}" :
                $"PointMarker_{gridCoord.x}_{gridCoord.y}_{gridCoord.z}";
            markerObj.transform.SetParent(transform);
            markerObj.transform.position = worldPos;
            markerObj.transform.localScale = Vector3.one * size;

            // 콜라이더 제거 (클릭 방해 방지)
            Collider col = markerObj.GetComponent<Collider>();
            if (col != null) Destroy(col);

            // 머티리얼 적용
            Renderer renderer = markerObj.GetComponent<Renderer>();
            renderer.material = mat;

            pointMarkers[gridCoord] = markerObj;
        }

        /// <summary>
        /// 특정 좌표의 포인트 마커 숨기기 (돌이 놓였을 때)
        /// </summary>
        public void HidePointMarker(Vector3Int coord)
        {
            if (pointMarkers.TryGetValue(coord, out GameObject marker))
            {
                marker.SetActive(false);
            }
        }

        /// <summary>
        /// 특정 좌표의 포인트 마커 표시 (돌이 제거됐을 때)
        /// </summary>
        public void ShowPointMarker(Vector3Int coord)
        {
            if (pointMarkers.TryGetValue(coord, out GameObject marker))
            {
                marker.SetActive(true);
            }
        }

        /// <summary>
        /// 모든 포인트 마커 표시
        /// </summary>
        private void ShowAllPointMarkers()
        {
            foreach (var marker in pointMarkers.Values)
            {
                if (marker != null)
                    marker.SetActive(true);
            }
        }

        /// <summary>
        /// 그리드 포인트 제거
        /// </summary>
        private void ClearGridPoints()
        {
            foreach (var point in gridPoints)
            {
                if (point != null)
                    Destroy(point);
            }
            gridPoints.Clear();

            // 포인트 마커도 제거
            foreach (var marker in pointMarkers.Values)
            {
                if (marker != null)
                    Destroy(marker);
            }
            pointMarkers.Clear();
        }

        /// <summary>
        /// 그리드 라인 생성
        /// </summary>
        private void CreateGridLine(Vector3 start, Vector3 end)
        {
            GameObject lineObj = new GameObject("GridLine");
            lineObj.transform.SetParent(transform);

            LineRenderer lr = lineObj.AddComponent<LineRenderer>();
            lr.positionCount = 2;
            lr.SetPosition(0, start);
            lr.SetPosition(1, end);
            lr.startWidth = gridLineWidth;
            lr.endWidth = gridLineWidth;

            if (gridLineMaterial != null)
            {
                lr.material = gridLineMaterial;
            }
            else
            {
                // 반투명 라인 머티리얼 생성
                Material lineMat = new Material(Shader.Find("Sprites/Default"));
                lineMat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                lineMat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                lineMat.renderQueue = 3000;
                lr.material = lineMat;
            }
            lr.startColor = gridColor;
            lr.endColor = gridColor;

            gridLines.Add(lineObj);
        }

        /// <summary>
        /// 돌 배치
        /// </summary>
        /// <param name="coord">좌표</param>
        /// <param name="playerValue">1(흑) 또는 2(백)</param>
        public void PlaceStone(Vector3Int coord, int playerValue)
        {
            if (stones.ContainsKey(coord))
            {
                Debug.LogWarning($"Stone already exists at {coord}");
                return;
            }

            GameObject prefab = playerValue == 1 ? blackStonePrefab : whiteStonePrefab;
            Vector3 worldPos = CoordinateConverter.GridToWorld(coord, cellSpacing);

            GameObject stone = Instantiate(prefab, worldPos, Quaternion.identity, transform);
            stone.SetActive(true);
            stone.name = $"Stone_{coord.x}_{coord.y}_{coord.z}";

            stones[coord] = stone;

            // 포인트 마커 숨기기
            HidePointMarker(coord);

            // LayerSlice에 등록
            if (layerSlice != null)
            {
                layerSlice.RegisterStone(coord, stone);
            }
        }

        /// <summary>
        /// 돌 제거
        /// </summary>
        public void RemoveStone(Vector3Int coord)
        {
            if (!stones.TryGetValue(coord, out GameObject stone))
                return;

            // LayerSlice에서 등록 해제
            if (layerSlice != null)
            {
                layerSlice.UnregisterStone(coord);
            }

            Destroy(stone);
            stones.Remove(coord);

            // 포인트 마커 다시 표시
            ShowPointMarker(coord);
        }

        /// <summary>
        /// 모든 돌 제거
        /// </summary>
        public void ClearAllStones()
        {
            foreach (var stone in stones.Values)
            {
                if (stone != null)
                    Destroy(stone);
            }
            stones.Clear();

            // 모든 포인트 마커 다시 표시
            ShowAllPointMarkers();

            if (layerSlice != null)
            {
                layerSlice.ClearAllStones();
            }

            ClearWinLine();
        }

        /// <summary>
        /// 그리드 제거
        /// </summary>
        private void ClearGrid()
        {
            foreach (var line in gridLines)
            {
                if (line != null)
                    Destroy(line);
            }
            gridLines.Clear();
            ClearGridPoints();
        }

        /// <summary>
        /// 승리 라인 표시
        /// </summary>
        public void ShowWinLine(List<Vector3Int> winningCoords)
        {
            ClearWinLine();

            if (winningCoords == null || winningCoords.Count < 2)
                return;

            // 시작점과 끝점 찾기
            Vector3Int first = winningCoords[0];
            Vector3Int last = winningCoords[winningCoords.Count - 1];

            // 정렬하여 일관된 방향으로
            winningCoords.Sort((a, b) =>
            {
                int result = a.x.CompareTo(b.x);
                if (result == 0) result = a.y.CompareTo(b.y);
                if (result == 0) result = a.z.CompareTo(b.z);
                return result;
            });

            Vector3 startPos = CoordinateConverter.GridToWorld(winningCoords[0], cellSpacing);
            Vector3 endPos = CoordinateConverter.GridToWorld(winningCoords[winningCoords.Count - 1], cellSpacing);

            // 양 끝으로 약간 연장
            Vector3 direction = (endPos - startPos).normalized;
            startPos -= direction * (cellSpacing * 0.3f);
            endPos += direction * (cellSpacing * 0.3f);

            winLineObject = new GameObject("WinLine");
            winLineObject.transform.SetParent(transform);

            LineRenderer lr = winLineObject.AddComponent<LineRenderer>();
            lr.positionCount = 2;
            lr.SetPosition(0, startPos);
            lr.SetPosition(1, endPos);
            lr.startWidth = winLineWidth;
            lr.endWidth = winLineWidth;

            if (winLineMaterial != null)
            {
                lr.material = winLineMaterial;
            }
            else
            {
                lr.material = new Material(Shader.Find("Sprites/Default"));
                lr.startColor = winLineColor;
                lr.endColor = winLineColor;
            }
        }

        /// <summary>
        /// 승리 라인 제거
        /// </summary>
        public void ClearWinLine()
        {
            if (winLineObject != null)
            {
                Destroy(winLineObject);
                winLineObject = null;
            }
        }

        /// <summary>
        /// 셀 간격 반환
        /// </summary>
        public float GetCellSpacing()
        {
            return cellSpacing;
        }

        private void OnDestroy()
        {
            ClearGrid();
            ClearAllStones();
        }

#if UNITY_EDITOR
        /// <summary>
        /// 에디터에서 그리드 미리보기 (Gizmos)
        /// </summary>
        private void OnDrawGizmos()
        {
            Gizmos.color = gridColor;

            for (int x = 0; x < CoordinateConverter.BOARD_SIZE; x++)
            {
                for (int y = 0; y < CoordinateConverter.BOARD_SIZE; y++)
                {
                    for (int z = 0; z < CoordinateConverter.BOARD_SIZE; z++)
                    {
                        Vector3 pos = CoordinateConverter.GridToWorld(new Vector3Int(x, y, z), cellSpacing);
                        Gizmos.DrawWireSphere(pos, 0.05f);
                    }
                }
            }
        }
#endif
    }

    /// <summary>
    /// 그리드 포인트에 부착되어 좌표 정보를 저장하는 컴포넌트
    /// </summary>
    public class GridPointMarker : MonoBehaviour
    {
        public Vector3Int GridCoord { get; set; }
    }
}
