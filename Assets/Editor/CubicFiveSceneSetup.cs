using UnityEngine;
using UnityEditor;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;
using CubicFive.Core;
using CubicFive.Input;
using CubicFive.UI;

namespace CubicFive.Editor
{
    /// <summary>
    /// Cubic Five 씬 자동 구성 에디터 스크립트
    /// 메뉴: CubicFive > Setup Scene
    /// </summary>
    public class CubicFiveSceneSetup : EditorWindow
    {
        [MenuItem("CubicFive/Setup Scene (Full)", false, 1)]
        public static void SetupFullScene()
        {
            if (!EditorUtility.DisplayDialog("Cubic Five Scene Setup",
                "현재 씬에 Cubic Five 게임 오브젝트를 생성합니다.\n기존 오브젝트는 유지됩니다.\n\n계속하시겠습니까?",
                "확인", "취소"))
            {
                return;
            }

            CreateGameManager();
            SetupCamera();
            CreateInteractionHandler();
            CreateUICanvas();
            CreatePrefabs();

            Debug.Log("Cubic Five Scene Setup Complete!");
            EditorUtility.DisplayDialog("완료", "씬 구성이 완료되었습니다.\n\nPlay 버튼을 눌러 테스트해보세요.", "확인");
        }

        [MenuItem("CubicFive/Create Game Manager Only", false, 10)]
        public static void CreateGameManagerOnly()
        {
            CreateGameManager();
        }

        [MenuItem("CubicFive/Create UI Canvas Only", false, 11)]
        public static void CreateUICanvasOnly()
        {
            CreateUICanvas();
        }

        [MenuItem("CubicFive/Create Prefabs Only", false, 12)]
        public static void CreatePrefabsOnly()
        {
            CreatePrefabs();
        }

        /// <summary>
        /// GameManager 오브젝트 생성
        /// </summary>
        private static void CreateGameManager()
        {
            // 기존 GameManager 확인
            GameManager existingGM = Object.FindAnyObjectByType<GameManager>();
            if (existingGM != null)
            {
                Debug.Log("GameManager already exists. Skipping creation.");
                Selection.activeGameObject = existingGM.gameObject;
                return;
            }

            // GameManager 오브젝트 생성
            GameObject gmObj = new GameObject("GameManager");
            gmObj.AddComponent<GameManager>();
            gmObj.AddComponent<BoardManager>();
            gmObj.AddComponent<GameState>();
            gmObj.AddComponent<GridVisualizer>();

            Undo.RegisterCreatedObjectUndo(gmObj, "Create GameManager");
            Selection.activeGameObject = gmObj;

            Debug.Log("GameManager created with BoardManager, GameState, GridVisualizer");
        }

        /// <summary>
        /// 카메라 설정
        /// </summary>
        private static void SetupCamera()
        {
            Camera mainCam = Camera.main;
            if (mainCam == null)
            {
                GameObject camObj = new GameObject("Main Camera");
                camObj.tag = "MainCamera";
                mainCam = camObj.AddComponent<Camera>();
                camObj.AddComponent<AudioListener>();
                Undo.RegisterCreatedObjectUndo(camObj, "Create Main Camera");
            }

            // CameraController 추가
            if (mainCam.GetComponent<CameraController>() == null)
            {
                mainCam.gameObject.AddComponent<CameraController>();
                Debug.Log("CameraController added to Main Camera");
            }

            // 카메라 위치 설정 (기본 Isometric 뷰)
            mainCam.transform.position = new Vector3(7, 7, 7);
            mainCam.transform.LookAt(Vector3.zero);
            mainCam.clearFlags = CameraClearFlags.SolidColor;
            mainCam.backgroundColor = new Color(0.95f, 0.95f, 0.97f); // #F2F2F7
        }

        /// <summary>
        /// InteractionHandler 생성
        /// </summary>
        private static void CreateInteractionHandler()
        {
            InteractionHandler existing = Object.FindAnyObjectByType<InteractionHandler>();
            if (existing != null)
            {
                Debug.Log("InteractionHandler already exists. Skipping creation.");
                return;
            }

            GameObject ihObj = new GameObject("InteractionHandler");
            ihObj.AddComponent<InteractionHandler>();

            Undo.RegisterCreatedObjectUndo(ihObj, "Create InteractionHandler");
            Debug.Log("InteractionHandler created");
        }

        /// <summary>
        /// UI Canvas 생성
        /// </summary>
        private static void CreateUICanvas()
        {
            // EventSystem 확인/생성
            if (Object.FindAnyObjectByType<EventSystem>() == null)
            {
                GameObject eventSystemObj = new GameObject("EventSystem");
                eventSystemObj.AddComponent<EventSystem>();
                eventSystemObj.AddComponent<StandaloneInputModule>();
                Undo.RegisterCreatedObjectUndo(eventSystemObj, "Create EventSystem");
            }

            // 기존 Canvas 확인
            Canvas existingCanvas = Object.FindAnyObjectByType<Canvas>();
            if (existingCanvas != null && existingCanvas.GetComponent<HUDManager>() != null)
            {
                Debug.Log("UI Canvas already exists. Skipping creation.");
                return;
            }

            // Canvas 생성
            GameObject canvasObj = new GameObject("Canvas_HUD");
            Canvas canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvasObj.AddComponent<CanvasScaler>();
            canvasObj.AddComponent<GraphicRaycaster>();

            // CanvasScaler 설정
            CanvasScaler scaler = canvasObj.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.matchWidthOrHeight = 0.5f;

            // HUDManager 추가
            HUDManager hudManager = canvasObj.AddComponent<HUDManager>();

            // === Top Panel (턴 표시) ===
            GameObject topPanel = CreateUIPanel(canvasObj.transform, "TopPanel",
                new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -100), new Vector2(0, 100));

            // Turn Text
            GameObject turnTextObj = CreateTextMeshPro(topPanel.transform, "TurnText",
                "Black's Turn", 36, TextAlignmentOptions.Center,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(400, 60));

            // Turn Indicator (색상 표시 원)
            GameObject turnIndicatorObj = CreateImage(topPanel.transform, "TurnIndicator",
                new Color(0.11f, 0.11f, 0.12f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-180, 0), new Vector2(40, 40));

            // Turn Count
            GameObject turnCountObj = CreateTextMeshPro(topPanel.transform, "TurnCountText",
                "Turn: 0", 24, TextAlignmentOptions.Right,
                new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-30, 0), new Vector2(150, 40));

            // === Coord Panel (선택된 좌표 표시) ===
            GameObject coordPanel = CreateUIPanel(canvasObj.transform, "CoordPanel",
                new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -180), new Vector2(300, 50));
            coordPanel.SetActive(false);

            Image coordPanelBg = coordPanel.GetComponent<Image>();
            if (coordPanelBg != null)
            {
                coordPanelBg.color = new Color(0, 0.48f, 1f, 0.9f); // Electric Blue
            }

            GameObject coordTextObj = CreateTextMeshPro(coordPanel.transform, "CoordText",
                "X:0  Y:0  Z:0", 28, TextAlignmentOptions.Center,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(280, 40));
            TextMeshProUGUI coordTMP = coordTextObj.GetComponent<TextMeshProUGUI>();
            if (coordTMP != null) coordTMP.color = Color.white;

            // === Bottom Panel (버튼들) ===
            GameObject bottomPanel = CreateUIPanel(canvasObj.transform, "BottomPanel",
                new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 150), new Vector2(0, 200));

            // Confirm Button (중앙 큰 버튼)
            GameObject confirmBtn = CreateButton(bottomPanel.transform, "ConfirmButton", "CONFIRM",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 20), new Vector2(200, 80),
                new Color(0, 0.48f, 1f)); // Electric Blue

            // Undo Button (왼쪽)
            GameObject undoBtn = CreateButton(bottomPanel.transform, "UndoButton", "UNDO",
                new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(80, 20), new Vector2(120, 50),
                new Color(0.5f, 0.5f, 0.5f));

            // Reset View Button (오른쪽)
            GameObject resetViewBtn = CreateButton(bottomPanel.transform, "ResetViewButton", "RESET VIEW",
                new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-80, 20), new Vector2(150, 50),
                new Color(0.5f, 0.5f, 0.5f));

            // === Right Panel (Layer Slider) ===
            GameObject rightPanel = CreateUIPanel(canvasObj.transform, "RightPanel",
                new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-60, 0), new Vector2(80, 400));

            // Layer Label
            GameObject layerLabel = CreateTextMeshPro(rightPanel.transform, "LayerLabel",
                "Layer", 20, TextAlignmentOptions.Center,
                new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -20), new Vector2(80, 30));

            // Layer Slider (Vertical)
            GameObject sliderObj = CreateVerticalSlider(rightPanel.transform, "LayerSlider",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(30, 250));

            // Layer Text
            GameObject layerTextObj = CreateTextMeshPro(rightPanel.transform, "LayerText",
                "All", 18, TextAlignmentOptions.Center,
                new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 30), new Vector2(80, 30));

            // Show All Toggle
            GameObject toggleObj = CreateToggle(rightPanel.transform, "ShowAllToggle", "All",
                new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 60), new Vector2(80, 30));

            // UILayerSlice 추가
            UILayerSlice layerSlice = rightPanel.AddComponent<UILayerSlice>();

            // === Game End Panel ===
            GameObject gameEndPanel = CreateUIPanel(canvasObj.transform, "GameEndPanel",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(500, 300));
            gameEndPanel.SetActive(false);

            Image gameEndBg = gameEndPanel.GetComponent<Image>();
            if (gameEndBg != null)
            {
                gameEndBg.color = new Color(0, 0, 0, 0.85f);
            }

            GameObject winnerTextObj = CreateTextMeshPro(gameEndPanel.transform, "WinnerText",
                "Winner!", 48, TextAlignmentOptions.Center,
                new Vector2(0.5f, 0.6f), new Vector2(0.5f, 0.6f), Vector2.zero, new Vector2(400, 80));
            TextMeshProUGUI winnerTMP = winnerTextObj.GetComponent<TextMeshProUGUI>();
            if (winnerTMP != null) winnerTMP.color = Color.white;

            GameObject restartBtn = CreateButton(gameEndPanel.transform, "RestartButton", "RESTART",
                new Vector2(0.5f, 0.2f), new Vector2(0.5f, 0.2f), Vector2.zero, new Vector2(200, 60),
                new Color(0, 0.48f, 1f));

            // === SerializedObject로 HUDManager 연결 ===
            SerializedObject hudSO = new SerializedObject(hudManager);
            hudSO.FindProperty("turnText").objectReferenceValue = turnTextObj.GetComponent<TextMeshProUGUI>();
            hudSO.FindProperty("turnIndicator").objectReferenceValue = turnIndicatorObj.GetComponent<Image>();
            hudSO.FindProperty("turnCountText").objectReferenceValue = turnCountObj.GetComponent<TextMeshProUGUI>();
            hudSO.FindProperty("coordPanel").objectReferenceValue = coordPanel;
            hudSO.FindProperty("coordText").objectReferenceValue = coordTextObj.GetComponent<TextMeshProUGUI>();
            hudSO.FindProperty("confirmButton").objectReferenceValue = confirmBtn.GetComponent<Button>();
            hudSO.FindProperty("undoButton").objectReferenceValue = undoBtn.GetComponent<Button>();
            hudSO.FindProperty("resetViewButton").objectReferenceValue = resetViewBtn.GetComponent<Button>();
            hudSO.FindProperty("gameEndPanel").objectReferenceValue = gameEndPanel;
            hudSO.FindProperty("winnerText").objectReferenceValue = winnerTextObj.GetComponent<TextMeshProUGUI>();
            hudSO.FindProperty("restartButton").objectReferenceValue = restartBtn.GetComponent<Button>();
            hudSO.ApplyModifiedProperties();

            // UILayerSlice 연결
            SerializedObject layerSO = new SerializedObject(layerSlice);
            layerSO.FindProperty("layerSlider").objectReferenceValue = sliderObj.GetComponent<Slider>();
            layerSO.FindProperty("layerText").objectReferenceValue = layerTextObj.GetComponent<TextMeshProUGUI>();
            layerSO.FindProperty("showAllToggle").objectReferenceValue = toggleObj.GetComponent<Toggle>();
            layerSO.ApplyModifiedProperties();

            Undo.RegisterCreatedObjectUndo(canvasObj, "Create UI Canvas");
            Debug.Log("UI Canvas created with all components");
        }

        /// <summary>
        /// 프리팹 생성
        /// </summary>
        private static void CreatePrefabs()
        {
            string prefabPath = "Assets/Prefabs";
            if (!AssetDatabase.IsValidFolder(prefabPath))
            {
                AssetDatabase.CreateFolder("Assets", "Prefabs");
            }

            // Black Stone
            CreateStonePrefab(prefabPath, "Stone_Black", new Color(0.11f, 0.11f, 0.12f));

            // White Stone
            CreateStonePrefab(prefabPath, "Stone_White", Color.white);

            // Ghost Stone (반투명)
            CreateStonePrefab(prefabPath, "Ghost_Stone", new Color(0, 0.48f, 1f, 0.4f), true);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("Prefabs created in Assets/Prefabs/");
        }

        private static void CreateStonePrefab(string path, string name, Color color, bool transparent = false)
        {
            string fullPath = $"{path}/{name}.prefab";

            // 기존 프리팹 확인
            GameObject existingPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(fullPath);
            if (existingPrefab != null)
            {
                Debug.Log($"Prefab {name} already exists. Skipping.");
                return;
            }

            // 임시 오브젝트 생성
            GameObject stoneObj = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            stoneObj.name = name;
            stoneObj.transform.localScale = Vector3.one * 0.4f;

            // 머티리얼 설정
            Renderer renderer = stoneObj.GetComponent<Renderer>();
            Material mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            mat.color = color;

            if (transparent)
            {
                // 투명 머티리얼 설정
                mat.SetFloat("_Surface", 1); // Transparent
                mat.SetFloat("_Blend", 0);
                mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                mat.SetInt("_ZWrite", 0);
                mat.renderQueue = 3000;
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            }

            renderer.material = mat;

            // 머티리얼 저장
            string matPath = $"{path}/M_{name}.mat";
            AssetDatabase.CreateAsset(mat, matPath);

            // 프리팹 저장
            PrefabUtility.SaveAsPrefabAsset(stoneObj, fullPath);

            // 임시 오브젝트 삭제
            Object.DestroyImmediate(stoneObj);
        }

        #region UI Helper Methods

        private static GameObject CreateUIPanel(Transform parent, string name,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 sizeDelta)
        {
            GameObject panel = new GameObject(name);
            panel.transform.SetParent(parent, false);

            RectTransform rt = panel.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;

            Image img = panel.AddComponent<Image>();
            img.color = new Color(0, 0, 0, 0); // 투명 배경

            return panel;
        }

        private static GameObject CreateTextMeshPro(Transform parent, string name, string text,
            int fontSize, TextAlignmentOptions alignment,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 sizeDelta)
        {
            GameObject textObj = new GameObject(name);
            textObj.transform.SetParent(parent, false);

            RectTransform rt = textObj.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;

            TextMeshProUGUI tmp = textObj.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.alignment = alignment;
            tmp.color = new Color(0.11f, 0.11f, 0.12f);

            return textObj;
        }

        private static GameObject CreateImage(Transform parent, string name, Color color,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 sizeDelta)
        {
            GameObject imgObj = new GameObject(name);
            imgObj.transform.SetParent(parent, false);

            RectTransform rt = imgObj.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;

            Image img = imgObj.AddComponent<Image>();
            img.color = color;

            return imgObj;
        }

        private static GameObject CreateButton(Transform parent, string name, string text,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 sizeDelta, Color bgColor)
        {
            GameObject btnObj = new GameObject(name);
            btnObj.transform.SetParent(parent, false);

            RectTransform rt = btnObj.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;

            Image img = btnObj.AddComponent<Image>();
            img.color = bgColor;

            Button btn = btnObj.AddComponent<Button>();
            btn.targetGraphic = img;

            // Button Text
            GameObject textObj = new GameObject("Text");
            textObj.transform.SetParent(btnObj.transform, false);

            RectTransform textRt = textObj.AddComponent<RectTransform>();
            textRt.anchorMin = Vector2.zero;
            textRt.anchorMax = Vector2.one;
            textRt.offsetMin = Vector2.zero;
            textRt.offsetMax = Vector2.zero;

            TextMeshProUGUI tmp = textObj.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = 24;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;

            return btnObj;
        }

        private static GameObject CreateVerticalSlider(Transform parent, string name,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 sizeDelta)
        {
            GameObject sliderObj = new GameObject(name);
            sliderObj.transform.SetParent(parent, false);

            RectTransform rt = sliderObj.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;

            Slider slider = sliderObj.AddComponent<Slider>();
            slider.direction = Slider.Direction.BottomToTop;
            slider.minValue = 0;
            slider.maxValue = 4;
            slider.wholeNumbers = true;
            slider.value = 2;

            // Background
            GameObject bgObj = CreateImage(sliderObj.transform, "Background",
                new Color(0.78f, 0.78f, 0.8f),
                new Vector2(0.5f, 0), new Vector2(0.5f, 1), Vector2.zero, new Vector2(10, 0));

            // Fill Area
            GameObject fillArea = new GameObject("Fill Area");
            fillArea.transform.SetParent(sliderObj.transform, false);
            RectTransform fillAreaRt = fillArea.AddComponent<RectTransform>();
            fillAreaRt.anchorMin = new Vector2(0.5f, 0);
            fillAreaRt.anchorMax = new Vector2(0.5f, 1);
            fillAreaRt.sizeDelta = new Vector2(10, 0);

            GameObject fill = CreateImage(fillArea.transform, "Fill",
                new Color(0, 0.48f, 1f),
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            // Handle Area
            GameObject handleArea = new GameObject("Handle Slide Area");
            handleArea.transform.SetParent(sliderObj.transform, false);
            RectTransform handleAreaRt = handleArea.AddComponent<RectTransform>();
            handleAreaRt.anchorMin = Vector2.zero;
            handleAreaRt.anchorMax = Vector2.one;
            handleAreaRt.offsetMin = Vector2.zero;
            handleAreaRt.offsetMax = Vector2.zero;

            GameObject handle = CreateImage(handleArea.transform, "Handle",
                Color.white,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(30, 20));

            slider.fillRect = fill.GetComponent<RectTransform>();
            slider.handleRect = handle.GetComponent<RectTransform>();

            return sliderObj;
        }

        private static GameObject CreateToggle(Transform parent, string name, string labelText,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 sizeDelta)
        {
            GameObject toggleObj = new GameObject(name);
            toggleObj.transform.SetParent(parent, false);

            RectTransform rt = toggleObj.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;

            Toggle toggle = toggleObj.AddComponent<Toggle>();
            toggle.isOn = true;

            // Background
            GameObject bg = CreateImage(toggleObj.transform, "Background",
                new Color(0.78f, 0.78f, 0.8f),
                new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(15, 0), new Vector2(20, 20));

            // Checkmark
            GameObject checkmark = CreateImage(bg.transform, "Checkmark",
                new Color(0, 0.48f, 1f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(14, 14));

            toggle.graphic = checkmark.GetComponent<Image>();
            toggle.targetGraphic = bg.GetComponent<Image>();

            // Label
            GameObject label = CreateTextMeshPro(toggleObj.transform, "Label", labelText,
                16, TextAlignmentOptions.Left,
                new Vector2(0, 0.5f), new Vector2(1, 0.5f), new Vector2(20, 0), new Vector2(-30, 20));

            return toggleObj;
        }

        #endregion
    }
}
