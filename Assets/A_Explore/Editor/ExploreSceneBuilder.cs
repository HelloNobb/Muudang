using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using static BUiPrefabBuilder;

// Explore 씬과 A 전용 UI 프리팹(장소 버튼, 소품 버튼)을 만든다. 다시 실행하면 덮어쓴다(GUID 유지).
// 모든 좌표는 640×360 캔버스 기준 픽셀이다. 상자·글자 헬퍼는 B의 BUiPrefabBuilder를, 씬·버튼·연결 헬퍼는 A 빌더끼리 같이 쓴다.
public static class ExploreSceneBuilder
{
    const string ScenePath = "Assets/A_Explore/Scenes/Explore.unity";
    internal const string PrefabFolder = "Assets/A_Explore/Prefab";
    internal const string GameStatePrefabPath = PrefabFolder + "/GameState.prefab";
    internal const string HudPrefabPath = "Assets/B_Result/Prefabs/Hud.prefab";

    static readonly Color Background = new Color(0.2f, 0.18f, 0.25f);
    static readonly Color ButtonColor = new Color(0.45f, 0.15f, 0.2f);
    static readonly Color LocationColor = new Color(1f, 0.8f, 0.35f);
    static readonly Color PropColor = new Color(0.85f, 0.75f, 0.55f);
    static readonly Color MapColor = new Color(0.16f, 0.22f, 0.2f);
    static readonly Color WarningColor = new Color(1f, 0.35f, 0.3f);

    // 프리팹 2개와 Explore 씬을 만들고 저장한다.
    [MenuItem("Tools/Jam/Build Explore Scene")]
    public static void Build()
    {
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        var locationButtonPrefab = SavePrefab(BuildLocationButton());
        var propButtonPrefab = SavePrefab(BuildPropButton());

        Transform canvas = NewScene();
        var screen = canvas.gameObject.AddComponent<ExploreScreen>();

        // 지도 화면
        RectTransform map = NewBox("MapPanel", canvas, MapColor);
        Place(map, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(0, -22));
        TMP_Text mapTitle = NewText("Title", map, 12, TextAlignmentOptions.Left);
        mapTitle.text = "지도";
        Place(mapTitle.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(16, -24), new Vector2(200, -4));
        RectTransform mapArea = NewRect("MapArea", map);
        Place(mapArea, Vector2.zero, Vector2.one, new Vector2(40, 56), new Vector2(-40, -56));
        Button submitButton = NewButton("SubmitButton", map, "점괘 내리러 가기", new Vector2(1, 0), new Vector2(-80, 26));

        // 장소 화면
        LocationView locationView = BuildLocationView(canvas, propButtonPrefab, out Button backButton);

        // 위쪽 수치(B의 HUD)와 타이머는 두 화면 위에 그린다.
        PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(HudPrefabPath), canvas);
        TMP_Text timerText = NewText("Timer", canvas, 12, TextAlignmentOptions.Center);
        Place(timerText.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-100, -44), new Vector2(100, -24));
        TMP_Text warning = NewText("TimeWarning", canvas, 12, TextAlignmentOptions.Center);
        warning.text = "시간이 얼마 남지 않았다!";
        warning.color = WarningColor;
        Place(warning.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-150, -64), new Vector2(150, -44));

        Wire(screen,
            ("gameStatePrefab", AssetDatabase.LoadAssetAtPath<GameState>(GameStatePrefabPath)),
            ("mapPanel", map.gameObject),
            ("mapArea", mapArea),
            ("locationButtonPrefab", locationButtonPrefab.GetComponent<Button>()),
            ("submitButton", submitButton),
            ("locationView", locationView),
            ("backButton", backButton),
            ("timerText", timerText),
            ("timeWarning", warning.gameObject));
        NewFader(canvas);

        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), ScenePath);
        Debug.Log("Explore 씬 생성 완료");
    }

    // 배경, 제목, 소품 영역, 뒤로 가기, 설명·피드백 글자, 장면 카드 팝업으로 이루어진 장소 화면.
    static LocationView BuildLocationView(Transform canvas, GameObject propButtonPrefab, out Button backButton)
    {
        RectTransform root = NewBox("LocationView", canvas, Placeholder);
        Place(root, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(0, -22));
        var view = root.gameObject.AddComponent<LocationView>();

        TMP_Text title = NewText("Title", root, 12, TextAlignmentOptions.Left);
        Place(title.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(16, -24), new Vector2(300, -4));
        RectTransform propArea = NewRect("PropArea", root);
        Place(propArea, Vector2.zero, Vector2.one, new Vector2(40, 56), new Vector2(-40, -56));
        backButton = NewButton("BackButton", root, "지도로", Vector2.zero, new Vector2(76, 26));

        TMP_Text tooltip = NewText("Tooltip", root, 12, TextAlignmentOptions.Center);
        Place(tooltip.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-170, 12), new Vector2(230, 40));
        TMP_Text feedback = NewText("Feedback", root, 12, TextAlignmentOptions.Center);
        feedback.color = WarningColor;
        Place(feedback.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-150, -84), new Vector2(150, -64));

        // 뒤의 소품이 눌리지 않게 화면 전체를 덮는 팝업.
        RectTransform popup = NewBox("CardPopup", root, new Color(0, 0, 0, 0.8f));
        Place(popup, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        popup.GetComponent<Image>().raycastTarget = true;
        RectTransform box = NewBox("Box", popup, new Color(Panel.r, Panel.g, Panel.b));
        Place(box, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-150, -120), new Vector2(150, 120));
        RectTransform picture = NewBox("Image", box, Placeholder);
        Place(picture, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-80, -130), new Vector2(80, -10)); // 카드 그림 원본 크기 160×120
        TMP_Text cardTitle = NewText("Title", box, 12, TextAlignmentOptions.Left);
        Place(cardTitle.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(12, -158), new Vector2(-12, -138));
        TMP_Text cardDescription = NewText("Description", box, 12, TextAlignmentOptions.TopLeft);
        Place(cardDescription.rectTransform, Vector2.zero, Vector2.one, new Vector2(12, 44), new Vector2(-12, -162));
        Button closeButton = NewButton("CloseButton", box, "닫기", new Vector2(0.5f, 0), new Vector2(0, 24));
        popup.gameObject.SetActive(false);

        Wire(view,
            ("background", root.GetComponent<Image>()),
            ("titleText", title),
            ("propArea", propArea),
            ("propButtonPrefab", propButtonPrefab.GetComponent<PropButton>()),
            ("tooltipText", tooltip),
            ("feedbackText", feedback),
            ("cardPopup", popup.gameObject),
            ("cardImage", picture.GetComponent<Image>()),
            ("cardTitle", cardTitle),
            ("cardDescription", cardDescription),
            ("cardCloseButton", closeButton));
        return view;
    }

    // 지도 위 장소 하이라이트 버튼. 위치는 ExploreScreen이 앵커로 정한다.
    static GameObject BuildLocationButton()
    {
        Button button = NewButton("LocationButton", null, "", new Vector2(0.5f, 0.5f), Vector2.zero);
        button.GetComponent<Image>().color = LocationColor;
        button.GetComponentInChildren<TMP_Text>().color = Color.black;
        ((RectTransform)button.transform).sizeDelta = new Vector2(100, 32);
        return button.gameObject;
    }

    // 장소 안 소품 버튼. 위치는 LocationView가 앵커로 정한다.
    static GameObject BuildPropButton()
    {
        Button button = NewButton("PropButton", null, "", new Vector2(0.5f, 0.5f), Vector2.zero);
        button.GetComponent<Image>().color = PropColor;
        TMP_Text label = button.GetComponentInChildren<TMP_Text>();
        label.color = Color.black;
        ((RectTransform)button.transform).sizeDelta = new Vector2(96, 36);
        Wire(button.gameObject.AddComponent<PropButton>(), ("button", button), ("label", label));
        return button.gameObject;
    }

    // 카메라, 640×360 기준 픽셀 캔버스, 새 Input System용 EventSystem이 있는 빈 씬을 연다.
    internal static Transform NewScene()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
        var camera = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener)) { tag = "MainCamera" }.GetComponent<Camera>();
        camera.orthographic = true;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = Background;

        var go = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        go.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        go.GetComponent<Canvas>().pixelPerfect = true;
        var scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(640, 360);
        scaler.matchWidthOrHeight = 0.5f;

        new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        return go.transform;
    }

    // 120×30 버튼. position은 anchor에서 버튼 중심까지의 거리다.
    internal static Button NewButton(string name, Transform parent, string label, Vector2 anchor, Vector2 position)
    {
        RectTransform rect = NewBox(name, parent, ButtonColor);
        rect.GetComponent<Image>().raycastTarget = true;
        Place(rect, anchor, anchor, position - new Vector2(60, 15), position + new Vector2(60, 15));
        NewText("Text", rect, 12, TextAlignmentOptions.Center).text = label;
        return rect.gameObject.AddComponent<Button>();
    }

    // 화면 전체를 덮는 검은 페이드 덮개. 다른 UI 위에 그려지도록 마지막에 만든다.
    internal static ScreenFader NewFader(Transform canvas)
    {
        RectTransform rect = NewBox("Fader", canvas, Color.black);
        Place(rect, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        return rect.gameObject.AddComponent<ScreenFader>();
    }

    // private [SerializeField] 필드에 참조를 넣는다.
    internal static void Wire(Object target, params (string field, Object value)[] values)
    {
        var serialized = new SerializedObject(target);
        foreach (var (field, value) in values) serialized.FindProperty(field).objectReferenceValue = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    // 임시 오브젝트를 프리팹으로 저장하고 지운 뒤 프리팹 에셋을 돌려준다.
    internal static GameObject SavePrefab(GameObject go)
    {
        var prefab = PrefabUtility.SaveAsPrefabAsset(go, $"{PrefabFolder}/{go.name}.prefab");
        Object.DestroyImmediate(go);
        return prefab;
    }
}
