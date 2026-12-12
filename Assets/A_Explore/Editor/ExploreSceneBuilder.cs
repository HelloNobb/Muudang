using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using static BUiPrefabBuilder;

// Explore 씬과 조사 지점 프리팹을 만든다. 지도는 B의 Map 프리팹(BMapBuilder)을 쓴다. 다시 실행하면 덮어쓴다(GUID 유지).
// 모든 좌표는 640×360 캔버스 기준 픽셀이다. 상자·글자 헬퍼는 B의 BUiPrefabBuilder를, 씬·버튼·연결 헬퍼는 A 빌더끼리 같이 쓴다.
public static class ExploreSceneBuilder
{
    const string ScenePath = "Assets/A_Explore/Scenes/Explore.unity";
    internal const string PrefabFolder = "Assets/A_Explore/Prefab";
    internal const string GameStatePrefabPath = PrefabFolder + "/GameState.prefab";
    internal const string HudPrefabPath = "Assets/B_Result/Prefabs/Hud.prefab";

    static readonly Color Background = new Color(0.2f, 0.18f, 0.25f);
    static readonly Color ButtonColor = new Color(0.45f, 0.15f, 0.2f);
    const string Art = "Assets/A_Explore/Art/Explore";
    static readonly Color WarningColor = new Color(1f, 0.35f, 0.3f);

    // 조사 지점 프리팹과 Explore 씬을 만들고 저장한다.
    [MenuItem("Tools/Jam/Build Explore Scene")]
    public static void Build()
    {
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        var markerPrefab = SavePrefab(BuildMarker());

        Transform canvas = NewScene();
        var screen = canvas.gameObject.AddComponent<ExploreScreen>();

        // 지도 화면
        var map = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(BMapBuilder.MapPath), canvas);
        Button submitButton = NewButton("SubmitButton", map.transform, "점괘 내리러 가기", new Vector2(1, 0), new Vector2(-80, 26));

        // 장소 화면
        LocationView locationView = BuildLocationView(canvas, markerPrefab);

        // 위쪽 수치(B의 HUD)와 타이머는 두 화면 위에 그린다.
        PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(HudPrefabPath), canvas);
        Plate("TimerPlate", canvas, new Vector2(0, 146), new Vector2(106, 22));
        TMP_Text timerText = NewText("Timer", canvas, 12, TextAlignmentOptions.Center);
        Place(timerText.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-100, -44), new Vector2(100, -24));
        TMP_Text warning = NewText("TimeWarning", canvas, 12, TextAlignmentOptions.Center);
        warning.text = "시간이 얼마 남지 않았다!";
        warning.color = WarningColor;
        warning.gameObject.AddComponent<Outline>();
        Place(warning.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-150, -64), new Vector2(150, -44));

        Wire(screen,
            ("gameStatePrefab", AssetDatabase.LoadAssetAtPath<GameState>(GameStatePrefabPath)),
            ("mapPanel", map),
            ("mapView", map.GetComponent<MapView>()),
            ("submitButton", submitButton),
            ("locationView", locationView),
            ("timerText", timerText),
            ("timeWarning", warning.gameObject));
        NewFader(canvas);

        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), ScenePath);
        Debug.Log("Explore 씬 생성 완료");
    }

    // 배경과 조사 지점은 같은 640×360 좌표계를 쓴다.
    static LocationView BuildLocationView(Transform canvas, GameObject markerPrefab)
    {
        RectTransform root = NewBox("LocationView", canvas, Color.white);
        Place(root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        var view = root.gameObject.AddComponent<LocationView>();
        Sprite Load(string file) => AssetDatabase.LoadAssetAtPath<Sprite>($"{Art}/{file}.png");
        view.rooms = new[] { Load("home"), Load("car"), Load("office") };
        // 원화의 왼쪽 위 기준 픽셀 좌표를 무대 중심 기준으로 변환한다.
        LocationView.Clue Clue(string id, int x, int y) => new LocationView.Clue
        {
            preview = Load($"Clues/{id}"), position = new Vector2(x - 320, 180 - y)
        };
        view.clues = new[]
        {
            Clue("shirt", 42, 118),
            Clue("laundry_basket", 150, 271),
            Clue("husband_drawer", 547, 258),
            Clue("blackbox", 212, 33),
            Clue("navigation", 328, 89),
            Clue("shopping_bag", 419, 183),
            Clue("monitor", 116, 94),
            Clue("desk_drawer", 205, 149),
            Clue("coat_pocket", 622, 107),
        };
        RectTransform propArea = NewRect("PropArea", root);
        Place(propArea, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        var ghost = NewRect("Ghost", root);
        ghost.sizeDelta = new Vector2(40, 48);
        var body = NewBox("Body", ghost, Color.white).GetComponent<Image>();
        body.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/A_Explore/Art/Hub/ghost.png");
        body.SetNativeSize();
        body.gameObject.AddComponent<FloatBob>();

        var title = Plate("Title", root, new Vector2(-272, 145), new Vector2(80, 22));
        var tooltip = Plate("Tooltip", root, new Vector2(0, -166), new Vector2(336, 22));
        var exit = Plate("Exit", root, new Vector2(0, -142), new Vector2(82, 22));
        exit.text = "지도로 [E]";
        ghost.SetAsLastSibling();
        TMP_Text feedback = NewText("Feedback", root, 12, TextAlignmentOptions.Center);
        feedback.color = WarningColor;
        feedback.gameObject.AddComponent<Outline>();
        Place(feedback.rectTransform, Vector2.one * 0.5f, Vector2.one * 0.5f, new Vector2(-150, -108), new Vector2(150, -88));

        // 카드 확인 중에는 이동을 멈추고 E만 받는다.
        RectTransform popup = NewBox("CardPopup", root, new Color(0, 0, 0, 0.8f));
        Place(popup, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        RectTransform box = NewBox("Box", popup, new Color(Panel.r, Panel.g, Panel.b));
        Place(box, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-166, -120), new Vector2(166, 120));
        RectTransform picture = NewBox("Image", box, Color.white);
        Place(picture, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-80, -130), new Vector2(80, -10)); // 카드 그림 원본 크기 160×120
        TMP_Text cardTitle = NewText("Title", box, 12, TextAlignmentOptions.Left);
        Place(cardTitle.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(12, -158), new Vector2(-12, -138));
        TMP_Text cardDescription = NewText("Description", box, 12, TextAlignmentOptions.TopLeft);
        Place(cardDescription.rectTransform, Vector2.zero, Vector2.one, new Vector2(12, 44), new Vector2(-12, -162));
        Plate("Close", box, new Vector2(0, -96), new Vector2(120, 24)).text = "[E] 닫기";
        popup.gameObject.SetActive(false);

        Wire(view,
            ("background", root.GetComponent<Image>()),
            ("titleText", title),
            ("propArea", propArea),
            ("markerPrefab", markerPrefab.GetComponent<PropMarker>()),
            ("ghost", ghost),
            ("exit", exit.transform.parent),
            ("tooltipText", tooltip),
            ("feedbackText", feedback),
            ("cardPopup", popup.gameObject),
            ("cardImage", picture.GetComponent<Image>()),
            ("cardTitle", cardTitle),
            ("cardDescription", cardDescription));
        return view;
    }

    static TMP_Text Plate(string name, Transform parent, Vector2 position, Vector2 size)
    {
        var rect = NewBox(name, parent, Panel);
        rect.sizeDelta = size;
        rect.anchoredPosition = position;
        return NewText("Text", rect, 12, TextAlignmentOptions.Center);
    }

    static GameObject BuildMarker()
    {
        var root = NewRect("PropMarker", null);
        var marker = root.gameObject.AddComponent<PropMarker>();
        marker.star = Plate("Star", root, Vector2.zero, new Vector2(16, 16));
        marker.star.transform.parent.gameObject.AddComponent<FloatBob>();
        return root.gameObject;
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
        var stage = NewRect("Stage", go.transform);
        stage.sizeDelta = scaler.referenceResolution;
        stage.gameObject.AddComponent<PixelStage>();
        return stage;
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
