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
    static readonly Color WarningColor = new Color(1f, 0.35f, 0.3f);

    // 조사 지점 프리팹과 Explore 씬을 만들고 저장한다.
    [MenuItem("Tools/Jam/Build Explore Scene")]
    public static void Build()
    {
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        BuildNow();
    }

    internal static void BuildNow()
    {
        var markerPrefab = SavePrefab(BuildMarker());

        Transform canvas = NewScene();
        var screen = canvas.gameObject.AddComponent<ExploreScreen>();

        // 지도 화면
        var map = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(BMapBuilder.MapPath), canvas);
        Button submitButton = NewButton("SubmitButton", map.transform, "점치러 가기", new Vector2(1, 0), new Vector2(-80, 26), ButtonStyle.Crimson);

        var journal = Plate("Journal", map.transform, new Vector2(-100, -155), new Vector2(414, 38), 0.88f);
        Place(journal.rectTransform, Vector2.zero, Vector2.one, new Vector2(12, 3), new Vector2(-12, -3));

        // 장소 화면
        LocationView locationView = BuildLocationView(canvas, markerPrefab);

        // 위쪽 수치(B의 HUD)와 타이머는 두 화면 위에 그린다.
        PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(HudPrefabPath), canvas);
        TMP_Text timerText = Plate("TimerPlate", canvas, new Vector2(0, 144), new Vector2(108, 19), 0.82f);
        TMP_Text warning = NewText("TimeWarning", canvas, 12, TextAlignmentOptions.Center);
        warning.text = "시간이 얼마 남지 않았어요!";
        warning.color = WarningColor;
        warning.gameObject.AddComponent<Outline>();
        Place(warning.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-150, -68), new Vector2(150, -48));

        Wire(screen,
            ("gameStatePrefab", AssetDatabase.LoadAssetAtPath<GameState>(GameStatePrefabPath)),
            ("mapPanel", map),
            ("mapView", map.GetComponent<MapView>()),
            ("submitButton", submitButton),
            ("journal", journal),
            ("locationView", locationView),
            ("lanternGlowSprite", AssetDatabase.LoadAssetAtPath<Sprite>("Assets/B_Result/Art/UI/fx_lantern_glow.png")),
            ("godRaySprite", AssetDatabase.LoadAssetAtPath<Sprite>("Assets/B_Result/Art/UI/fx_godray.png")),
            ("timerText", timerText),
            ("timeWarning", warning.gameObject));
        NewFader(canvas);

        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), ScenePath);
        Debug.Log("Explore 씬 생성 완료");
    }

    // 배경과 조사 지점은 같은 640×360 좌표계를 쓴다. World 컨테이너가 2.5D 패럴랙스와 미세 흔들림을 담당한다.
    static LocationView BuildLocationView(Transform canvas, GameObject markerPrefab)
    {
        RectTransform root = NewBox("LocationView", canvas, Color.clear);
        Place(root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        var view = root.gameObject.AddComponent<LocationView>();
        view.rooms = ExploreRooms.Build();

        RectTransform world = NewRect("World", root);
        Place(world, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        world.localScale = Vector3.one;

        RectTransform roomBgRect = NewBox("RoomBg", world, Color.white);
        Place(roomBgRect, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        Image roomBg = roomBgRect.GetComponent<Image>();

        RectTransform propArea = NewRect("PropArea", world);
        Place(propArea, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

        var exit = Plate("Exit", world, new Vector2(0, -142), new Vector2(88, 18), 0.72f);

        var ghost = NewRect("Ghost", world);
        ghost.sizeDelta = new Vector2(44, 52); // 비행 프레임 크기
        var shadow = NewBox("Shadow", ghost, new Color(1f, 1f, 1f, 0.36f));
        shadow.GetComponent<Image>().sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/B_Result/Art/UI/fx_shadow.png");
        shadow.sizeDelta = new Vector2(26, 7);
        shadow.anchoredPosition = new Vector2(0, -24);
        var glow = NewBox("Glow", ghost, new Color(0.62f, 1.32f, 1.32f, 0.42f));
        glow.GetComponent<Image>().sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/B_Result/Art/UI/fx_ghost_glow.png");
        glow.sizeDelta = new Vector2(96, 96);
        glow.anchoredPosition = Vector2.zero;
        var body = NewBox("Body", ghost, Color.white).GetComponent<Image>();
        body.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(MiniArtFolder + "/ghost_fly_0_0.png");
        body.SetNativeSize();
        body.gameObject.AddComponent<FloatBob>();

        var title = Plate("Title", root, new Vector2(-262, 144), new Vector2(102, 19), 0.82f);
        var progress = Plate("Progress", root, new Vector2(242, 144), new Vector2(140, 19), 0.82f);
        var tooltip = Plate("Tooltip", root, new Vector2(0, -168), new Vector2(240, 18), 0.78f);

        // 카드 확인 중에는 이동을 멈추고 클릭·키보드 입력을 받는다.
        RectTransform popup = NewBox("CardPopup", root, new Color(0, 0, 0, 0.8f));
        Place(popup, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        RectTransform box = NewBox("Box", popup, Color.white);
        Skin(box, "panel_frame");
        Place(box, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-188, -130), new Vector2(188, 130));
        RectTransform pictureFrame = NewBox("WindowFrame", box, Color.white);
        Skin(pictureFrame, "window_frame");
        Place(pictureFrame, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-83, -135), new Vector2(83, -9));
        RectTransform picture = NewBox("Window", box, new Color(0.25f, 0.21f, 0.33f));
        picture.gameObject.AddComponent<RectMask2D>();
        var image = NewBox("Image", picture, Color.white).GetComponent<Image>();
        Place(picture, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-80, -132), new Vector2(80, -12)); // 카드 그림 원본 크기 160×120
        TMP_Text cardTitle = NewText("Title", box, 12, TextAlignmentOptions.Left);
        cardTitle.color = Yellow;
        Place(cardTitle.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(14, -160), new Vector2(-14, -140));
        TMP_Text cardDescription = NewText("Description", box, 12, TextAlignmentOptions.TopLeft);
        cardDescription.color = Cream;
        Place(cardDescription.rectTransform, Vector2.zero, Vector2.one, new Vector2(14, 42), new Vector2(-14, -164));
        var action = Plate("Action", box, new Vector2(0, -101), new Vector2(336, 26));

        // 기억 보기: 팝업 상자 위를 덮는 어두운 판 위에 홀로 카드를 띄운다. 판을 클릭하면 닫힌다.
        RectTransform memoryView = NewBox("MemoryView", popup, new Color(0.06f, 0.04f, 0.11f, 0.9f));
        Place(memoryView, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        memoryView.GetComponent<Image>().raycastTarget = true;
        memoryView.gameObject.AddComponent<Button>().transition = Selectable.Transition.None;
        var memoryCard = (HoloCard)PrefabUtility.InstantiatePrefab(HoloCardBuilder.BuildPrefab(), memoryView);
        ((RectTransform)memoryCard.transform).anchoredPosition = new Vector2(0, 12);
        TMP_Text memoryHint = NewText("Hint", memoryView, 12, TextAlignmentOptions.Center);
        memoryHint.text = "아무 곳이나 눌러 닫기";
        memoryHint.color = new Color32(184, 169, 201, 255);
        Place(memoryHint.rectTransform, new Vector2(0, 0.5f), new Vector2(1, 0.5f), new Vector2(0, -144), new Vector2(0, -128));
        memoryView.gameObject.SetActive(false);
        popup.gameObject.SetActive(false);

        const string UiArt = "Assets/B_Result/Art/UI";
        Wire(view,
            ("background", root.GetComponent<Image>()),
            ("world", world),
            ("roomBackground", roomBg),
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
            ("lanternGlowSprite", AssetDatabase.LoadAssetAtPath<Sprite>($"{UiArt}/fx_lantern_glow.png")),
            ("godRaySprite", AssetDatabase.LoadAssetAtPath<Sprite>($"{UiArt}/fx_godray.png")),
            ("clickRingSprite", AssetDatabase.LoadAssetAtPath<Sprite>($"{UiArt}/fx_click_ring.png")),
            ("choiceNormalSprite", AssetDatabase.LoadAssetAtPath<Sprite>($"{UiArt}/btn_dark_normal.png")),
            ("choiceSelectedSprite", AssetDatabase.LoadAssetAtPath<Sprite>($"{UiArt}/btn_primary_normal.png")),
            ("memoryView", memoryView.gameObject),
            ("memoryCard", memoryCard),
            ("ghostBody", body));
        WireSprites(view, "ghostFlyFrames", MiniArtFolder, "ghost_fly_");
        return view;
    }

    static TMP_Text Plate(string name, Transform parent, Vector2 position, Vector2 size, float alpha = 1f)
    {
        var rect = NewBox(name, parent, Color.white);
        Skin(rect, "plate_dark");
        if (alpha < 1f) rect.GetComponent<Image>().color = new Color(1f, 1f, 1f, alpha);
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
        var badge = NewBox("Hint", root, Color.white);
        Skin(badge, "marker_badge");
        badge.sizeDelta = new Vector2(20, 20);
        badge.anchoredPosition = Vector2.zero;
        marker.star = NewText("Text", badge, 12, TextAlignmentOptions.Center);
        marker.star.color = Cream;
        badge.gameObject.AddComponent<FloatBob>();
        return root.gameObject;
    }

    // 카메라(URP 포스트프로세싱 포함), 640×360 기준 픽셀 캔버스, 새 Input System용 EventSystem이 있는 빈 씬을 연다.
    internal static Transform NewScene()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
        var camera = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener)) { tag = "MainCamera" }.GetComponent<Camera>();
        camera.orthographic = true;
        camera.orthographicSize = 5f;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = Background;
        camera.gameObject.AddComponent<AtmosphereVolume>();

        var go = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        canvas.worldCamera = camera;
        canvas.planeDistance = 10f;
        canvas.pixelPerfect = true;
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

    // 120×30 픽셀아트 4상태 버튼. position은 anchor에서 버튼 중심까지의 거리다.
    internal static Button NewButton(string name, Transform parent, string label, Vector2 anchor, Vector2 position,
        ButtonStyle style = ButtonStyle.Crimson)
    {
        RectTransform rect = NewBox(name, parent, Color.white);
        rect.GetComponent<Image>().raycastTarget = true;
        Place(rect, anchor, anchor, position - new Vector2(60, 15), position + new Vector2(60, 15));
        var text = NewText("Text", rect, 12, TextAlignmentOptions.Center);
        text.text = label;
        var button = rect.gameObject.AddComponent<Button>();
        StyleButton(button, style);
        return button;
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
