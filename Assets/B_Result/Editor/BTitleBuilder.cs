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
    static readonly Color Ink = new Color32(59, 44, 74, 255);
    static readonly Color Cream = new Color32(255, 246, 230, 255);
    static readonly Color Yellow = new Color32(255, 211, 122, 255);

    enum Corner { BottomLeft, BottomRight, TopRight }

    // 장마다 4칸. 칸마다 (말풍선 글, 위치)를 적고, 글이 없는 칸은 비운다. // TODO(기획): 대사
    static readonly (string text, Corner corner)[][][] Captions =
    {
        new[]
        {
            new[] { ("무직. 오늘도 별일 없음.", Corner.BottomLeft) },
            new[] { ("저녁은 라면!", Corner.BottomLeft) },
            new (string, Corner)[0],
            new[] { ("…그렇게 죽었다.", Corner.BottomRight) },
        },
        new[]
        {
            new[] { ("갈 데도 없고…", Corner.BottomLeft) },
            new[] { ("신령님, 오소서~", Corner.BottomLeft) },
            new[] { ("어? 어어?", Corner.BottomLeft) },
            new (string, Corner)[0],
        },
        new[]
        {
            new[] { ("혹시… 신령님?!", Corner.BottomLeft) },
            new[] { ("꺄아! 실물이 더 빛나세요!", Corner.BottomLeft), ("저 그냥 백수인데요…", Corner.TopRight) },
            new[] { ("안 돼요! 믿는 사람이 저뿐이라…", Corner.BottomLeft) },
            new[] { ("제가 꼭 띄워 드릴게요, 신령님!", Corner.BottomLeft) },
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
        BSceneBuilder.SaveScene("Title");
        PutFirstInBuildSettings();
    }

    static TitleScreen BuildTitle(Transform canvas)
    {
        RectTransform root = BSceneBuilder.NewPanel("Title", canvas);
        var title = root.gameObject.AddComponent<TitleScreen>();
        NewPicture("Background", root, "Title/title_bg", Vector2.zero);
        // 점집 간판 글씨. 배경 그림에는 빈 간판만 있다.
        TMP_Text sign = NewText("SignText", root, 12, TextAlignmentOptions.Center);
        sign.text = "무우당";
        sign.color = new Color32(248, 230, 174, 255);
        Place(sign.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(436, -225), new Vector2(490, -209));
        BSceneBuilder.NewPanel("Characters", root); // 캐릭터를 여기에 붙이면 배경 앞, 로고와 버튼 뒤에 그려진다.

        // 로고 자리(320×150). 비워 둔다. 글자로 쓰려면 LogoText에 적고, 그림으로 쓰려면 Logo의 Image에 스프라이트를 넣고 켠다.
        RectTransform logo = NewBox("Logo", root, Color.white);
        Place(logo, new Vector2(0, 1), new Vector2(0, 1), new Vector2(20, -180), new Vector2(340, -30));
        logo.GetComponent<Image>().enabled = false;
        NewText("LogoText", logo, 72, TextAlignmentOptions.Center);

        title.startButton = NewRoundButton("StartButton", root, "새 게임", new Vector2(0, 1), new Vector2(180, -212), Yellow);
        title.quitButton = NewRoundButton("QuitButton", root, "끝내기", new Vector2(0, 1), new Vector2(180, -248), Cream);
        return title;
    }

    static IntroScreen BuildIntro(Transform canvas)
    {
        // 화면 전체가 클릭을 받는다.
        RectTransform root = NewBox("Intro", canvas, new Color32(70, 54, 89, 255));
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
        line.text = "첫 손님이 문을 두드린다"; // TODO(기획)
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
        UseBubble(box);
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
        UseBubble((RectTransform)button.transform);
        button.GetComponentInChildren<TMP_Text>().color = Ink;
        ColorBlock colors = button.colors; // 기본값은 마우스를 올려도 거의 티가 나지 않는다.
        colors.highlightedColor = new Color(0.85f, 0.85f, 0.85f);
        colors.pressedColor = new Color(0.65f, 0.65f, 0.65f);
        button.colors = colors;
        return button;
    }

    static void UseBubble(RectTransform rect)
    {
        var image = rect.GetComponent<Image>();
        image.sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{Art}/bubble.png");
        image.type = Image.Type.Sliced;
    }

    // 게임이 시작화면부터 켜지게 맨 앞에 넣는다. 다른 씬의 순서는 그대로 둔다.
    static void PutFirstInBuildSettings()
    {
        var others = EditorBuildSettings.scenes.Where(scene => scene.path != ScenePath);
        EditorBuildSettings.scenes = others.Prepend(new EditorBuildSettingsScene(ScenePath, true)).ToArray();
    }
}
