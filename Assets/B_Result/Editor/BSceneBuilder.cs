using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using static BUiPrefabBuilder;

// B 담당 씬 3개(Request, Result, Ending)를 만든다. 다시 실행하면 씬을 덮어쓴다.
// 모든 좌표는 640×360 캔버스 기준 픽셀이다.
public static class BSceneBuilder
{
    internal const string SceneFolder = "Assets/B_Result/Scenes";
    static readonly Color Background = new Color(0.2f, 0.18f, 0.25f);

    [MenuItem("Tools/Jam/Rebuild All UI & Scenes")]
    public static void RebuildAll()
    {
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        BUiPrefabBuilder.Build();
        BMapBuilder.BuildNow();
        BTitleBuilder.BuildNow();
        BuildNow();
        HubSceneBuilder.BuildNow();
        ExploreSceneBuilder.BuildNow();
        Debug.Log("모든 UI 프리팹과 씬(Title·Hub·Request·Explore·Result·Ending) 재생성 완료");
    }

    [MenuItem("Tools/Jam/B/씬 생성 (덮어쓰기)")]
    public static void Build()
    {
        if (!Application.isBatchMode && AssetDatabase.IsValidFolder(SceneFolder) && !EditorUtility.DisplayDialog("B 씬 생성",
                "Request, Result, Ending 씬과 UI 프리팹을 새로 만들어 덮어쓴다. 손으로 고친 내용은 사라진다.", "덮어쓰기", "취소")) return;
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        BUiPrefabBuilder.Build();
        BuildNow();
    }

    internal static void BuildNow()
    {
        if (!AssetDatabase.IsValidFolder(SceneFolder)) AssetDatabase.CreateFolder("Assets/B_Result", "Scenes");
        BuildRequest();
        BuildResult();
        BuildEnding();
        AddToBuildSettings();
    }

    static void BuildRequest()
    {
        Transform canvas = NewScene();
        AddBootstrap(Phase.Request, false);
        var screen = canvas.gameObject.AddComponent<RequestScreen>();

        RectTransform client = NewSolid("Client", canvas, Panel);
        Place(client, new Vector2(0, 1), new Vector2(0, 1), new Vector2(20, -66), new Vector2(210, -16));
        screen.clientText = NewText("Text", client, 12, TextAlignmentOptions.Left);
        screen.clientText.color = Cream;
        Place(screen.clientText.rectTransform, Vector2.zero, Vector2.one, new Vector2(14, 6), new Vector2(-10, -6));

        screen.dialogue = AddPrefab<DialogueBox>("DialogueBox", canvas);

        RectTransform question = NewSolid("Question", canvas, Panel);
        Place(question, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-280, -130), new Vector2(280, 110));
        screen.questionRoot = question.gameObject;
        screen.questionText = NewText("Text", question, 24, TextAlignmentOptions.Center);
        screen.questionText.color = Yellow;
        Place(screen.questionText.rectTransform, Vector2.zero, Vector2.one, new Vector2(24, 64), new Vector2(-24, -18));
        screen.mapButton = NewButton("MapButton", question, "지도 펼치기", new Vector2(0.5f, 0), new Vector2(0, 34), ButtonStyle.Primary);
        SaveScene("Request");
    }

    static void BuildResult()
    {
        Transform canvas = NewScene();
        AddBootstrap(Phase.Submit, true);
        var screen = canvas.gameObject.AddComponent<ResultScreen>();
        AddBackground(canvas, "Assets/A_Explore/Art/Hub/request_room.png"); // 점사를 보던 방에서 판정도 한다. A의 그림을 같이 쓴다.

        SubmitPanel submit = BuildSubmitPanel(canvas);
        screen.submitPanel = submit.gameObject;
        screen.verdictPanel = BuildVerdictPanel(canvas, submit);
        screen.shopPanel = BuildShopPanel(canvas);
        AddPrefab<Hud>("Hud", canvas);

        // HUD까지 덮도록 맨 마지막에 둔다.
        RectTransform fader = NewBox("Fader", canvas, new Color(0f, 0f, 0f, 0f));
        Place(fader, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        screen.verdictPanel.GetComponent<VerdictPanel>().fader = fader.gameObject.AddComponent<ScreenFader>();

        // 켤 패널은 ResultScreen이 Start에서 정한다. 그 전에 패널이 먼저 시작되지 않게 꺼 둔다.
        screen.submitPanel.SetActive(false);
        screen.verdictPanel.SetActive(false);
        screen.shopPanel.SetActive(false);
        SaveScene("Result");
    }

    static SubmitPanel BuildSubmitPanel(Transform canvas)
    {
        RectTransform root = NewPanel("SubmitPanel", canvas);
        var panel = root.gameObject.AddComponent<SubmitPanel>();
        panel.cardPrefab = AssetDatabase.LoadAssetAtPath<DraggableCard>($"{Folder}/Card.prefab");
        panel.previews = AssetDatabase.FindAssets("t:Sprite", new[] { "Assets/A_Explore/Art/Explore/Clues" })
            .Select(guid => AssetDatabase.LoadAssetAtPath<Sprite>(AssetDatabase.GUIDToAssetPath(guid))).ToArray();

        // shortcut: 카드 10장(5×2)까지 들어간다. 한 에피소드에서 더 모을 수 있게 되면 ScrollRect로 바꾼다.
        RectTransform list = NewRect("CardList", root);
        Place(list, Vector2.zero, Vector2.zero, new Vector2(14, 134), new Vector2(410, 326));
        var grid = list.gameObject.AddComponent<GridLayoutGroup>();
        grid.cellSize = new Vector2(72, 92);
        grid.spacing = new Vector2(8, 8);
        panel.cardList = list;

        panel.slots = new CardSlot[3];
        for (int i = 0; i < panel.slots.Length; i++)
        {
            panel.slots[i] = AddPrefab<CardSlot>("CardSlot", root);
            var slot = (RectTransform)panel.slots[i].transform;
            Place(slot, Vector2.zero, Vector2.zero, new Vector2(82 + i * 90, 16), new Vector2(162 + i * 90, 116));
        }

        // 카드 목록과 슬롯 사이 빈 줄에 조작을 알려 준다.
        RectTransform guide = NewPlate("Guide", root);
        Place(guide, Vector2.zero, Vector2.zero, new Vector2(8, 117), new Vector2(416, 134));
        var guideText = NewText("Text", guide, 12, TextAlignmentOptions.Center);
        guideText.color = Cream;
        guideText.text = "마우스를 올려 미리보기 · 드래그나 우클릭으로 아래 칸에 제출";

        // 상세 보기: 탐색의 기억 카드와 같은 홀로 카드(176×246). 아래 16픽셀은 닫기 안내 자리다.
        RectTransform detail = NewSolid("Detail", root, Plum);
        Place(detail, Vector2.zero, Vector2.zero, new Vector2(426, 50), new Vector2(628, 326));
        panel.detailRoot = detail.gameObject;
        panel.detailCardView = (HoloCard)PrefabUtility.InstantiatePrefab(HoloCardBuilder.BuildPrefab(), detail);
        ((RectTransform)panel.detailCardView.transform).anchoredPosition = new Vector2(0, 11);

        panel.submitButton = NewButton("SubmitButton", root, "무당에게 전하기", Vector2.zero, new Vector2(527, 33), ButtonStyle.Primary);

        // 뒤의 카드와 버튼이 눌리지 않게 화면 전체를 덮는다.
        RectTransform confirm = NewBox("Confirm", root, new Color(0, 0, 0, 0.8f));
        Place(confirm, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        confirm.GetComponent<Image>().raycastTarget = true;
        panel.confirmRoot = confirm.gameObject;
        RectTransform confirmBox = NewSolid("Box", confirm, Plum);
        Place(confirmBox, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-176, -60), new Vector2(176, 68));
        TMP_Text message = NewText("Text", confirm, 24, TextAlignmentOptions.Center);
        message.color = Yellow;
        message.text = "정말 아무것도 안 전할까?";
        Place(message.rectTransform, new Vector2(0, 0.5f), new Vector2(1, 0.5f), new Vector2(0, 18), new Vector2(0, 58));
        TMP_Text reason = NewText("Reason", confirm, 12, TextAlignmentOptions.Center);
        reason.color = Cream;
        reason.text = "아래 칸에 놓은 장면이 없어 근거 없이 점을 친다.";
        Place(reason.rectTransform, new Vector2(0, 0.5f), new Vector2(1, 0.5f), new Vector2(0, 0), new Vector2(0, 16));
        panel.confirmYes = NewButton("Yes", confirm, "그래, 안 전한다", new Vector2(0.5f, 0.5f), new Vector2(-70, -26), ButtonStyle.Crimson);
        panel.confirmNo = NewButton("No", confirm, "다시 고른다", new Vector2(0.5f, 0.5f), new Vector2(70, -26), ButtonStyle.Secondary);
        return panel;
    }

    static GameObject BuildVerdictPanel(Transform canvas, SubmitPanel submit)
    {
        RectTransform root = NewPanel("VerdictPanel", canvas);
        var panel = root.gameObject.AddComponent<VerdictPanel>();
        panel.submitPanel = submit;

        // 의뢰 듣기와 같은 무당 시점 점집. 그림과 대사창은 A의 점집 빌더 것을 같이 쓴다.
        RectTransform stage = HubSceneBuilder.ArtImage("Stage", root, "request_room.png", Vector2.zero, new Vector2(640, 360)).rectTransform;
        panel.stageRoot = stage.gameObject;
        panel.clientImage = HubSceneBuilder.ArtImage("Client", stage, "portrait_client.png", Vector2.zero, new Vector2(128, 160));
        HubSceneBuilder.ArtImage("Table", stage, "request_table.png", new Vector2(0, -120), new Vector2(640, 120));
        RectTransform phone = NewBox("Phone", stage, Color.white);
        Skin(phone, "prop_phone", sliced: false);
        Place(phone, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(204, -76), new Vector2(236, -52));
        panel.phone = phone;

        BuildReport(panel);
        panel.dialogue = HubSceneBuilder.BuildDialogue(root);
        return root.gameObject;
    }

    internal static void BuildReport(VerdictPanel panel)
    {
        panel.cardPrefab = BVerdictCardBuilder.Build();
        RectTransform result = NewSolid("Result", panel.transform, Plum);
        result.sizeDelta = new Vector2(452, 84);
        result.anchoredPosition = new Vector2(0, -91);
        panel.resultRoot = result.gameObject;

        var label = NewText("Title", result, 12, TextAlignmentOptions.Center);
        label.text = "결과";
        label.color = Cream;
        Place(label.rectTransform, Vector2.up, Vector2.one, new Vector2(12, -22), new Vector2(-12, -4));
        var rule = NewBox("TitleRule", result, Slot);
        Place(rule, Vector2.up, Vector2.one, new Vector2(12, -24), new Vector2(-12, -23));

        panel.moneyText = Stat("Money", "복채", "icon_coin", -148);
        panel.reputationText = Stat("Reputation", "평판", "icon_star", 0);
        panel.trustText = Stat("Trust", "신뢰도", "icon_heart", 148);
        foreach (int x in new[] { -74, 74 })
        {
            var divider = NewBox("Divider", result, Slot);
            divider.sizeDelta = new Vector2(1, 44);
            divider.anchoredPosition = new Vector2(x, -10);
        }
        panel.nextButton = NewButton("NextButton", panel.transform, "다음",
            new Vector2(0.5f, 0.5f), new Vector2(0, -156), ButtonStyle.Primary);

        TMP_Text Stat(string name, string caption, string iconName, float x)
        {
            var icon = NewBox(name + "Icon", result, Color.white).GetComponent<Image>();
            icon.sprite = UiSprite(iconName);
            icon.SetNativeSize();
            icon.rectTransform.anchoredPosition = new Vector2(x - 6 * caption.Length - 2, 6);
            var heading = NewText(name + "Label", result, 12, TextAlignmentOptions.Center);
            heading.text = caption;
            heading.color = Yellow;
            Place(heading.rectTransform, Vector2.one * 0.5f, Vector2.one * 0.5f,
                new Vector2(x - 40, -2), new Vector2(x + 56, 14));
            var text = NewText(name, result, 24, TextAlignmentOptions.Center);
            text.color = Cream;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            Place(text.rectTransform, Vector2.one * 0.5f, Vector2.one * 0.5f,
                new Vector2(x - 70, -35), new Vector2(x + 70, -3));
            return text;
        }
    }

    static GameObject BuildShopPanel(Transform canvas)
    {
        RectTransform root = NewPanel("ShopPanel", canvas);
        var panel = root.gameObject.AddComponent<ShopPanel>();
        AddUpgradeRow(panel.spirit, "Spirit", root, 70);
        AddUpgradeRow(panel.money, "Money", root, 16);
        AddUpgradeRow(panel.trust, "Trust", root, -38);
        panel.nextButton = NewButton("NextButton", root, "다음 의뢰", new Vector2(0.5f, 0), new Vector2(0, 50), ButtonStyle.Primary);
        return root.gameObject;
    }

    static void AddUpgradeRow(ShopPanel.Upgrade upgrade, string name, Transform parent, float y)
    {
        RectTransform row = NewSolid(name, parent, Plum);
        Place(row, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-234, y - 24), new Vector2(234, y + 24));
        upgrade.label = NewText("Label", row, 12, TextAlignmentOptions.Left);
        upgrade.label.color = Cream;
        Place(upgrade.label.rectTransform, Vector2.zero, Vector2.one, new Vector2(16, 0), new Vector2(-210, 0));
        upgrade.priceText = NewText("Price", row, 12, TextAlignmentOptions.Right);
        upgrade.priceText.color = Yellow;
        Place(upgrade.priceText.rectTransform, Vector2.zero, Vector2.one, new Vector2(250, 0), new Vector2(-144, 0));
        upgrade.buyButton = NewButton("BuyButton", row, "사기", new Vector2(1, 0.5f), new Vector2(-72, 0), ButtonStyle.Secondary);
    }

    static void BuildEnding()
    {
        Transform canvas = NewScene();
        AddBootstrap(Phase.Ending, false);
        var screen = canvas.gameObject.AddComponent<EndingScreen>();
        AddBackground(canvas, "Assets/B_Result/Art/Ending/ending_bg.png");
        BEndingBuilder.AddStreet(canvas, screen);
        BTitleBuilder.AddSign(canvas);
        RectTransform box = NewSolid("Box", canvas, Plum); // 해와 점집을 가리지 않게 왼쪽 하늘에 둔다.
        Place(box, new Vector2(0, 1), new Vector2(0, 1), new Vector2(20, -128), new Vector2(344, -14));
        screen.statsText = NewText("Stats", box, 24, TextAlignmentOptions.Center);
        screen.statsText.color = Yellow;
        Place(screen.statsText.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(12, -78), new Vector2(-12, -10));
        screen.closingText = NewText("Closing", box, 12, TextAlignmentOptions.Center);
        screen.closingText.color = Cream;
        Place(screen.closingText.rectTransform, Vector2.zero, new Vector2(1, 0), new Vector2(14, 10), new Vector2(-14, 36));
        screen.restartButton = NewButton("RestartButton", canvas, "처음으로", new Vector2(0, 1), new Vector2(180, -248), ButtonStyle.Primary);
        SaveScene("Ending");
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

    // 프로젝트에 있는 에피소드를 id 순서로 모두 넣는다.
    static void AddBootstrap(Phase phase, bool prefillCards)
    {
        var bootstrap = new GameObject("StandaloneBootstrap").AddComponent<StandaloneBootstrap>();
        bootstrap.startPhase = phase;
        bootstrap.prefillCards = prefillCards;
        bootstrap.episodes = AssetDatabase.FindAssets("t:EpisodeData")
            .Select(guid => AssetDatabase.LoadAssetAtPath<EpisodeData>(AssetDatabase.GUIDToAssetPath(guid)))
            .OrderBy(episode => episode.id).ToList();
        if (bootstrap.episodes.Count == 0)
            Debug.LogWarning("에피소드 에셋이 아직 없다. A의 에셋을 받은 뒤 다시 생성하거나 StandaloneBootstrap에 직접 넣을 것.");
    }

    internal static void SaveScene(string name)
    {
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), $"{SceneFolder}/{name}.unity");
    }

    // A가 등록한 씬은 그대로 두고 빠진 B 씬만 뒤에 더한다.
    static void AddToBuildSettings()
    {
        List<EditorBuildSettingsScene> scenes = EditorBuildSettings.scenes.ToList();
        foreach (string name in new[] { "Request", "Result", "Ending" })
        {
            string path = $"{SceneFolder}/{name}.unity";
            if (scenes.All(scene => scene.path != path)) scenes.Add(new EditorBuildSettingsScene(path, true));
        }
        EditorBuildSettings.scenes = scenes.ToArray();
    }

    static T AddPrefab<T>(string name, Transform parent) where T : Component
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{Folder}/{name}.prefab");
        return ((GameObject)PrefabUtility.InstantiatePrefab(prefab, parent)).GetComponent<T>();
    }

    // 화면을 꽉 채우는 640×360 배경 그림.
    static void AddBackground(Transform canvas, string path)
    {
        RectTransform rect = NewBox("Background", canvas, Color.white);
        rect.GetComponent<Image>().sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        rect.sizeDelta = new Vector2(640, 360);
    }

    // 금테 장식이 있는 9분할 패널.
    static RectTransform NewSolid(string name, Transform parent, Color color)
    {
        RectTransform rect = NewBox(name, parent, Color.white);
        Skin(rect, "panel_frame");
        return rect;
    }

    // 얇은 안내·배지용 어두운 9분할 바.
    static RectTransform NewPlate(string name, Transform parent)
    {
        RectTransform rect = NewBox(name, parent, Color.white);
        Skin(rect, "plate_dark");
        return rect;
    }

    // HUD 아래를 채우는 투명 패널.
    internal static RectTransform NewPanel(string name, Transform parent)
    {
        RectTransform rect = NewRect(name, parent);
        Place(rect, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        return rect;
    }

    // 120×30 픽셀아트 4상태 버튼. position은 anchor에서 버튼 중심까지의 거리다.
    internal static Button NewButton(string name, Transform parent, string label, Vector2 anchor, Vector2 position,
        ButtonStyle style = ButtonStyle.Secondary)
    {
        RectTransform rect = NewBox(name, parent, Color.white);
        rect.GetComponent<Image>().raycastTarget = true;
        Place(rect, anchor, anchor, position - new Vector2(60, 15), position + new Vector2(60, 15));
        TMP_Text text = NewText("Text", rect, 12, TextAlignmentOptions.Center);
        text.text = label;
        var button = rect.gameObject.AddComponent<Button>();
        StyleButton(button, style);
        return button;
    }
}
