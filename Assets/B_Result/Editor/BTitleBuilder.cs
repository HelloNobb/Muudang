using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static BUiPrefabBuilder;

// 시작화면과 인트로가 있는 Title 씬을 만든다. 다시 실행하면 덮어쓴다.
// 모든 좌표는 640×360 캔버스 기준 픽셀이다.
public static class BTitleBuilder
{
    const string Art = "Assets/B_Result/Art";
    internal const string ScenePath = BSceneBuilder.SceneFolder + "/Title.unity";

    enum Corner { BottomLeft, BottomRight, TopRight }

    // 장마다 4칸. 칸마다 (말풍선 글, 위치)를 적고, 글이 없는 칸은 비운다. // TODO(기획): 대사
    static readonly (string text, Corner corner)[][][] Captions =
    {
        new[]
        {
            new[] { ("오늘도 서류 탈락. 이걸로 마흔일곱 번째다.", Corner.BottomLeft) },
            new[] { ("몰라, 일단 라면이나 먹자!", Corner.BottomLeft) },
            new[] { ("모, 목에 걸렸…!", Corner.BottomLeft) },
            new[] { ("잠깐, 저거… 나잖아?!", Corner.BottomRight) },
        },
        new[]
        {
            new[] { ("갈 데도 없는데…\n어, 저긴 불이 켜져 있네?", Corner.BottomLeft) },
            new[] { ("비나이다, 비나이다.\n아무 신이라도 와 주세요!", Corner.BottomLeft) },
            new[] { ("잠깐, 나 부른 거 아니잖아!", Corner.BottomLeft) },
            new[] { ("응? 등이 왜\n이렇게 무겁지…?", Corner.BottomLeft), ("아, 안 떨어져!", Corner.BottomRight) },
        },
        new[]
        {
            new[] { ("이 서늘한 기운… 설마, 신령님?!", Corner.BottomLeft), ("아, 안녕하세요…", Corner.TopRight) },
            new[] { ("드디어 와 주셨네요!\n제가 1호 팬이에요!", Corner.BottomLeft), ("저 그냥 백수인데요…", Corner.TopRight) },
            new[] { ("안 돼요! 믿는 사람이\n저뿐이라 사라지나 봐요!", Corner.BottomLeft) },
            new[] { ("손님을 모아요!\n신령님은 제가 꼭 띄울게요!", Corner.BottomLeft), ("저… 취업한 거예요?", Corner.TopRight) },
        },
    };

    // 칸 왼쪽 위 좌표. 그림 크기는 360×166과 252×166이다.
    static readonly Vector2[] PanelPositions = { new Vector2(10, -10), new Vector2(378, -10), new Vector2(10, -184), new Vector2(270, -184) };

    [MenuItem("Tools/Jam/B/시작화면 씬 생성 (덮어쓰기)")]
    public static void Build()
    {
        if (!Application.isBatchMode && System.IO.File.Exists(ScenePath) && !EditorUtility.DisplayDialog("B 시작화면 생성",
                "Title 씬을 새로 만들어 덮어쓴다. 손으로 고친 내용은 사라진다.", "덮어쓰기", "취소")) return;
        if (!Application.isBatchMode && !UnityEditor.SceneManagement.EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        Transform canvas = BSceneBuilder.NewScene();
        TitleScreen title = BuildTitle(canvas);
        title.intro = BuildIntro(canvas);
        title.intro.gameObject.SetActive(false);

        RectTransform cover = NewBox("Fader", canvas, Color.black); // 인트로까지 덮게 맨 앞에 둔다.
        Place(cover, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        title.fader = cover.gameObject.AddComponent<ScreenFader>();
        BSceneBuilder.SaveScene("Title");
        PutFirstInBuildSettings();
    }

    static TitleScreen BuildTitle(Transform canvas)
    {
        RectTransform root = BSceneBuilder.NewPanel("Title", canvas);
        var title = root.gameObject.AddComponent<TitleScreen>();
        NewPicture("Background", root, "Title/title_bg", Vector2.zero);

        // 빛은 주기를 서로 다르게 주어 따로따로 숨 쉬게 한다. 좌표는 Title/Fx 그림이 배경에서 있던 자리다.
        foreach ((int x, int y, float period) in StarSpots) AddGlow("Star", root, "star", x, y, 0f, 0.9f, period, x * 0.1f);
        Image streak = NewPicture("ShootingStar", root, "Title/Fx/shooting_star", Vector2.zero).GetComponent<Image>();
        streak.color = Color.clear;
        TitleGlow moonHalo = AddGlow("MoonHalo", root, "moon_outer", 458, 0, 0.05f, 0.5f, 7f, 0.9f);
        TitleGlow moon = AddGlow("Moon", root, "moon_inner", 489, 23, 0.05f, 0.5f, 7f, 0f);
        AddHover(moon, null, moon, moonHalo);
        moon.gameObject.AddComponent<TitleShootingStar>().streak = streak;
        TitleGlow house = AddGlow("HouseLight", root, "house_light", 363, 230, 0f, 0.65f, 5f, 0f);
        TitleGlow lanternLeft = AddGlow("LanternLeft", root, "lantern_l", 295, 200, 0.03f, 0.26f, 4.5f, 0.3f);
        TitleGlow lanternRight = AddGlow("LanternRight", root, "lantern_r", 583, 201, 0.03f, 0.26f, 4.5f, 0.6f);
        lanternLeft.hoverBoost = lanternRight.hoverBoost = 0.18f;
        AddHover(lanternLeft, null, lanternLeft);
        AddHover(lanternRight, null, lanternRight);
        AddGlow("StreetLamp", root, "lamp", 72, 170, 0.05f, 0.4f, 6f, 0.5f);
        AddLoop("Cloth", root, "cloth", 16, 6f).anchoredPosition = new Vector2(402, -236);
        AddSign(root);
        foreach (Vector2 home in WispHomes) AddWisp(root, home);

        BSceneBuilder.NewPanel("Characters", root); // 캐릭터를 여기에 붙이면 배경 앞, 로고와 버튼 뒤에 그려진다.
        AddCat(root);

        title.logo = NewPicture("Logo", root, "Title/title_logo", new Vector2(20, -30)); // 로고를 바꾸려면 같은 이름의 320×150 그림으로 덮어쓴다.

        title.startButton = NewRoundButton("StartButton", root, "새 게임", new Vector2(0, 1), new Vector2(180, -212), Yellow);
        title.quitButton = NewRoundButton("QuitButton", root, "끝내기", new Vector2(0, 1), new Vector2(180, -248), Cream);
        AddHover(title.startButton, AddPaw(title.startButton), house, lanternLeft, lanternRight); // 새 게임에 마우스를 올리면 점집이 환해진다.
        AddHover(title.quitButton, AddPaw(title.quitButton));
        return title;
    }

    // 별 그림(5×5)의 왼쪽 위 좌표와 반짝이는 주기. 로고와 달을 피한다.
    static readonly (int x, int y, float period)[] StarSpots =
    {
        (38, 26, 4.5f), (112, 12, 6f), (206, 22, 5f), (296, 14, 7f), (356, 46, 5.5f), (416, 20, 4f), (428, 92, 6.5f), (616, 22, 5f)
    };

    // 혼불이 떠다니는 자리. 화면 왼쪽 아래에서 잰 픽셀이다.
    static readonly Vector2[] WispHomes = { new Vector2(292, 96), new Vector2(345, 205), new Vector2(606, 178) };

    static TitleGlow AddGlow(string name, Transform parent, string file, int x, int y, float low, float high, float period, float phase)
    {
        var glow = NewPicture(name, parent, $"Title/Fx/{file}", new Vector2(x, -y)).gameObject.AddComponent<TitleGlow>();
        (glow.low, glow.high, glow.period, glow.phase) = (low, high, period, phase);
        return glow;
    }

    // 버튼은 어두워지는 대신 발바닥 표시가 뜬다.
    static void AddHover(Component target, GameObject mark, params TitleGlow[] lights)
    {
        target.GetComponent<Image>().raycastTarget = true;
        var hover = target.gameObject.AddComponent<TitleHover>();
        hover.mark = mark;
        hover.lights = lights;
        if (target is not Button button) return;
        ColorBlock colors = button.colors;
        colors.highlightedColor = Color.white;
        button.colors = colors;
    }

    // 마우스를 올린 버튼 왼쪽에 뜨는 고양이 발바닥.
    static GameObject AddPaw(Button button)
    {
        RectTransform paw = NewPicture("Paw", button.transform, "Title/Fx/paw", Vector2.zero);
        paw.anchorMin = paw.anchorMax = new Vector2(0, 0.5f);
        paw.pivot = new Vector2(1, 0.5f);
        paw.anchoredPosition = new Vector2(-6, 0);
        paw.gameObject.SetActive(false);
        return paw.gameObject;
    }

    // 여러 장이 한 파일에 있는 그림은 RawImage로 한 칸씩 보여 준다. 위치는 부모 왼쪽 위 기준이다.
    static RawImage NewSheet(string name, Transform parent, string file, int columns, int rows)
    {
        RectTransform rect = NewRect(name, parent);
        var image = rect.gameObject.AddComponent<RawImage>();
        image.texture = AssetDatabase.LoadAssetAtPath<Texture2D>($"{Art}/Title/Fx/{file}.png");
        image.raycastTarget = false;
        image.uvRect = new Rect(0, 1f - 1f / rows, 1f / columns, 1f / rows);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
        rect.sizeDelta = new Vector2(image.texture.width / columns, image.texture.height / rows);
        return image;
    }

    static RectTransform AddLoop(string name, Transform parent, string file, int count, float framesPerSecond)
    {
        RawImage image = NewSheet(name, parent, file, count, 1);
        var loop = image.gameObject.AddComponent<SheetLoop>();
        loop.count = count;
        loop.framesPerSecond = framesPerSecond;
        return image.rectTransform;
    }

    static void AddWisp(Transform parent, Vector2 home)
    {
        RectTransform root = NewRect("Wisp", parent);
        root.anchorMin = root.anchorMax = Vector2.zero;
        root.anchoredPosition = home;
        root.gameObject.AddComponent<TitleWisp>().home = home;
        TitleGlow glow = AddGlow("Glow", root, "wisp_glow", 0, 0, 0.04f, 0.18f, 3.5f, home.x * 0.01f);
        RectTransform flame = AddLoop("Flame", root, "wisp", 8, 8f);
        foreach (var rect in new[] { (RectTransform)glow.transform, flame })
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
        }
    }

    // 발끝이 길 위(위에서 334픽셀)에 닿는다. 처음에는 새 게임 버튼 아래에서 출발한다.
    internal static TitleCat AddCat(Transform parent)
    {
        RectTransform root = NewRect("Cat", parent);
        root.anchorMin = root.anchorMax = Vector2.zero;
        root.pivot = new Vector2(0.5f, 0);
        root.anchoredPosition = new Vector2(150, 26);
        var cat = root.gameObject.AddComponent<TitleCat>();
        RectTransform shadow = NewPicture("Shadow", root, "Title/Fx/cat_shadow", Vector2.zero);
        shadow.GetComponent<Image>().color = new Color(1, 1, 1, 0.4f);
        cat.body = NewSheet("Body", root, "cat_sheet", 16, 16);
        cat.body.raycastTarget = true;
        cat.eyelids = NewSheet("Eyelids", cat.body.transform, "cat_sheet", 16, 16); // 몸과 함께 뒤집힌다.
        RectTransform body = cat.body.rectTransform;
        RectTransform heart = NewPicture("Heart", root, "Title/Fx/heart", Vector2.zero);
        cat.heart = heart.GetComponent<Image>();
        foreach (RectTransform rect in new[] { shadow, body, heart })
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0);
            rect.anchoredPosition = Vector2.zero;
        }
        shadow.anchoredPosition = new Vector2(0, -1);
        body.anchoredPosition = new Vector2(0, -2); // 칸 아래쪽 두 줄은 윤곽선과 여백이다.
        return cat;
    }

    // 점집 간판 글씨. 시작화면과 엔딩의 배경 그림에는 빈 간판만 있다.
    internal static void AddSign(Transform parent)
    {
        TMP_Text sign = NewText("SignText", parent, 12, TextAlignmentOptions.Center);
        sign.text = "무우당";
        sign.color = new Color32(247, 228, 177, 255);
        Place(sign.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(436, -225), new Vector2(490, -209));
    }

    static IntroScreen BuildIntro(Transform canvas)
    {
        // 화면 전체가 클릭을 받는다.
        RectTransform root = NewBox("Intro", canvas, Ink);
        Place(root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        root.GetComponent<Image>().raycastTarget = true;
        var intro = root.gameObject.AddComponent<IntroScreen>();

        intro.pages = new GameObject[Captions.Length];
        for (int page = 0; page < Captions.Length; page++)
        {
            RectTransform pageRoot = BSceneBuilder.NewPanel($"Page{page + 1}", root);
            intro.pages[page] = pageRoot.gameObject;
            for (int i = 0; i < PanelPositions.Length; i++)
            {
                RectTransform panel = NewPicture($"Panel{i + 1}", pageRoot, $"Intro/intro_{page + 1}_{i + 1}", PanelPositions[i]);
                foreach ((string text, Corner corner) in Captions[page][i]) AddCaption(panel, text, corner);
                panel.gameObject.SetActive(false);
            }
            pageRoot.gameObject.SetActive(false);
        }

        RectTransform logo = BSceneBuilder.NewPanel("Logo", root);
        NewPicture("Image", logo, "Title/title_logo", new Vector2(160, -80));
        TMP_Text line = NewText("Line", logo, 12, TextAlignmentOptions.Center);
        line.text = "그렇게, 무우당이 문을 열었다."; // TODO(기획)
        line.color = Yellow;
        Place(line.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(0, -260), new Vector2(0, -236));
        logo.gameObject.SetActive(false);
        intro.logo = logo.gameObject;

        intro.skipButton = NewRoundButton("SkipButton", root, "건너뛰기", new Vector2(1, 0), new Vector2(-52, 24), Ink);
        intro.skipButton.GetComponentInChildren<TMP_Text>().color = Cream; // 말풍선과 헷갈리지 않게 반전한다.
        ((RectTransform)intro.skipButton.transform).sizeDelta = new Vector2(64, 20);

        intro.popSound = root.gameObject.AddComponent<AudioSource>();
        intro.popSound.playOnAwake = false;
        intro.popSound.clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/B_Result/Audio/pop.wav");
        return intro;
    }

    // 글 길이에 맞게 늘어나는 말풍선. 오른쪽 아래 것은 건너뛰기 버튼 왼쪽에 놓는다.
    static void AddCaption(Transform panel, string text, Corner corner)
    {
        RectTransform box = NewBox("Caption", panel, Cream);
        Round(box);
        bool right = corner != Corner.BottomLeft, top = corner == Corner.TopRight;
        box.anchorMin = box.anchorMax = box.pivot = new Vector2(right ? 1 : 0, top ? 1 : 0);
        box.anchoredPosition = top ? new Vector2(-10, -10) : right ? new Vector2(-84, 10) : new Vector2(10, 10);

        var layout = box.gameObject.AddComponent<HorizontalLayoutGroup>();
        layout.padding = new RectOffset(8, 8, 3, 3);
        layout.childControlWidth = layout.childControlHeight = true;
        var fitter = box.gameObject.AddComponent<ContentSizeFitter>();
        fitter.horizontalFit = fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        TMP_Text label = NewText("Text", box, 12, TextAlignmentOptions.Left);
        label.text = text;
        label.color = Ink;
    }

    // 원본 크기 그림. position은 부모 왼쪽 위에서 그림 왼쪽 위까지의 거리다.
    static RectTransform NewPicture(string name, Transform parent, string file, Vector2 position)
    {
        RectTransform rect = NewBox(name, parent, Color.white);
        var image = rect.GetComponent<Image>();
        image.sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{Art}/{file}.png");
        image.SetNativeSize();
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
        rect.anchoredPosition = position;
        return rect;
    }

    static Button NewRoundButton(string name, Transform parent, string label, Vector2 anchor, Vector2 position, Color color)
    {
        Button button = BSceneBuilder.NewButton(name, parent, label, anchor, position);
        button.GetComponent<Image>().color = color;
        return button;
    }

    // 게임이 시작화면부터 켜지게 맨 앞에 넣는다. 다른 씬의 순서는 그대로 둔다.
    static void PutFirstInBuildSettings()
    {
        var others = EditorBuildSettings.scenes.Where(scene => scene.path != ScenePath);
        EditorBuildSettings.scenes = others.Prepend(new EditorBuildSettingsScene(ScenePath, true)).ToArray();
    }
}
