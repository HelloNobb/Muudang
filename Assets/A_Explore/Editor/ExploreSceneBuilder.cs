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
    internal const string MiniArtFolder = "Assets/A_Explore/Art/Mini";

    static readonly Color Background = new Color(0.2f, 0.18f, 0.25f);
    static readonly Color ButtonColor = new Color(0.45f, 0.15f, 0.2f);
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

        var journal = Plate("Journal", map.transform, new Vector2(-100, -155), new Vector2(420, 38));
        Place(journal.rectTransform, Vector2.zero, Vector2.one, new Vector2(10, 2), new Vector2(-10, -2));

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
            ("journal", journal),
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
        view.rooms = ExploreRooms.Build();
        RectTransform propArea = NewRect("PropArea", root);
        Place(propArea, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        var ghost = NewRect("Ghost", root);
        ghost.sizeDelta = new Vector2(44, 52); // 비행 프레임 크기
        var body = NewBox("Body", ghost, Color.white).GetComponent<Image>();
        body.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(MiniArtFolder + "/ghost_fly_0_0.png");
        body.SetNativeSize();
        body.gameObject.AddComponent<FloatBob>();

        var title = Plate("Title", root, new Vector2(-258, 145), new Vector2(108, 22));
        var progress = Plate("Progress", root, new Vector2(239, 145), new Vector2(146, 22));
        var tooltip = Plate("Tooltip", root, new Vector2(0, -166), new Vector2(308, 22));
        var exit = Plate("Exit", root, new Vector2(0, -142), new Vector2(96, 22));
        ghost.SetAsLastSibling();

        // 카드 확인 중에는 이동을 멈추고 E만 받는다.
        RectTransform popup = NewBox("CardPopup", root, new Color(0, 0, 0, 0.8f));
        Place(popup, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        RectTransform boxFrame = NewBox("BoxFrame", popup, Cream);
        Round(boxFrame);
        Place(boxFrame, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-188, -130), new Vector2(188, 130));
        RectTransform box = NewBox("Box", popup, Plum);
        Round(box);
        Place(box, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-186, -128), new Vector2(186, 128));
        RectTransform pictureFrame = NewBox("WindowFrame", box, Slot);
        Place(pictureFrame, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-82, -132), new Vector2(82, -8));
        RectTransform picture = NewBox("Window", box, new Color(0.25f, 0.21f, 0.33f));
        picture.gameObject.AddComponent<RectMask2D>();
        var image = NewBox("Image", picture, Color.white).GetComponent<Image>();
        Place(picture, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-80, -130), new Vector2(80, -10)); // 카드 그림 원본 크기 160×120
        TMP_Text cardTitle = NewText("Title", box, 12, TextAlignmentOptions.Left);
        cardTitle.color = Cream;
        Place(cardTitle.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(12, -158), new Vector2(-12, -138));
        TMP_Text cardDescription = NewText("Description", box, 12, TextAlignmentOptions.TopLeft);
        cardDescription.color = Cream;
        Place(cardDescription.rectTransform, Vector2.zero, Vector2.one, new Vector2(12, 36), new Vector2(-12, -162));
        var action = Plate("Action", box, new Vector2(0, -101), new Vector2(332, 26));
        popup.gameObject.SetActive(false);

        Wire(view,
            ("background", root.GetComponent<Image>()),
            ("titleText", title),
            ("propArea", propArea),
            ("markerPrefab", markerPrefab.GetComponent<PropMarker>()),
            ("ghost", ghost),
            ("exit", exit.transform.parent),
            ("tooltipText", tooltip),
            ("progressText", progress),
            ("exitText", exit),
            ("actionText", action),
            ("cardPopup", popup.gameObject),
            ("cardImage", image),
            ("cardTitle", cardTitle),
            ("cardDescription", cardDescription),
            ("ghostBody", body));
        WireSprites(view, "ghostFlyFrames", MiniArtFolder, "ghost_fly_");
        return view;
    }

    static TMP_Text Plate(string name, Transform parent, Vector2 position, Vector2 size)
    {
        var rect = NewBox(name, parent, Panel);
        Round(rect);
        rect.sizeDelta = size;
        rect.anchoredPosition = position;
        var text = NewText("Text", rect, 12, TextAlignmentOptions.Center);
        text.color = Cream;
        return text;
    }

    static GameObject BuildMarker()
    {
        var root = NewRect("PropMarker", null);
        var marker = root.gameObject.AddComponent<PropMarker>();
        marker.star = Plate("Hint", root, Vector2.zero, new Vector2(18, 18));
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
        Round(rect);
        rect.GetComponent<Image>().raycastTarget = true;
        Place(rect, anchor, anchor, position - new Vector2(60, 15), position + new Vector2(60, 15));
        var text = NewText("Text", rect, 12, TextAlignmentOptions.Center);
        text.text = label;
        text.color = Cream;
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

    // 폴더에서 이름이 prefix로 시작하는 스프라이트를 파일 이름 순서로 배열 필드에 넣는다. 없으면 빈 배열이다.
    internal static void WireSprites(Object target, string field, string folder, string prefix)
    {
        var paths = System.Array.ConvertAll(AssetDatabase.FindAssets("t:Sprite", new[] { folder }), AssetDatabase.GUIDToAssetPath);
        paths = System.Array.FindAll(paths, path => System.IO.Path.GetFileName(path).StartsWith(prefix));
        System.Array.Sort(paths, System.StringComparer.Ordinal);
        var serialized = new SerializedObject(target);
        var property = serialized.FindProperty(field);
        property.arraySize = paths.Length;
        for (int i = 0; i < paths.Length; i++) property.GetArrayElementAtIndex(i).objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>(paths[i]);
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
