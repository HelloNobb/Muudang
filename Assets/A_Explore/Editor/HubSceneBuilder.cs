using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using static BUiPrefabBuilder;
using static ExploreSceneBuilder;

// Hub(점집) 씬과 손님 프리팹을 만든다. 다시 실행하면 덮어쓴다(GUID 유지).
// 그림은 Art/Hub의 파일 이름으로 찾고, 없으면 단색 상자로 둔다. 좌표는 화면 중심 기준 640×360 픽셀이다.
public static class HubSceneBuilder
{
    const string ScenePath = "Assets/A_Explore/Scenes/Hub.unity";
    const string ArtFolder = "Assets/A_Explore/Art/Hub";

    // 손님 프리팹과 Hub 씬을 만들고 저장한다.
    [MenuItem("Tools/Jam/Build Hub Scene")]
    public static void Build()
    {
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        var customerPrefab = SavePrefab(ArtImage("Customer", null, "customer_1.png", Vector2.zero, new Vector2(32, 48)).gameObject);

        Transform canvas = NewScene();
        var screen = canvas.gameObject.AddComponent<HubScreen>();

        RectTransform room = ArtImage("Room", canvas, "room.png", Vector2.zero, new Vector2(640, 360)).rectTransform;
        ArtImage("Ghost", room, "ghost.png", new Vector2(0, 90), new Vector2(40, 48)).gameObject.AddComponent<FloatBob>();
        ArtImage("Shaman", room, "shaman.png", new Vector2(0, 30), new Vector2(48, 48));
        RectTransform cushion = ArtImage("Cushion", room, "cushion.png", new Vector2(0, -30), new Vector2(32, 16)).rectTransform;

        PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(HudPrefabPath), canvas);
        Button requestButton = NewButton("RequestButton", canvas, "의뢰받기", Vector2.zero, new Vector2(80, 26));
        TMP_Text queueText = NewText("QueueText", canvas, 12, TextAlignmentOptions.Center);
        Place(queueText.rectTransform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-120, 8), new Vector2(0, 28));
        VisualNovelDialogue dialogue = BuildDialogue(canvas);
        RectTransform question = BuildQuestion(canvas, out TMP_Text questionText, out Button mapButton);

        var customerSprites = AssetDatabase.FindAssets("customer_ t:Sprite", new[] { ArtFolder })
            .Select(guid => AssetDatabase.LoadAssetAtPath<Sprite>(AssetDatabase.GUIDToAssetPath(guid))).ToArray();
        var serialized = new SerializedObject(screen);
        var spritesProperty = serialized.FindProperty("customerSprites");
        spritesProperty.arraySize = customerSprites.Length;
        for (int i = 0; i < customerSprites.Length; i++) spritesProperty.GetArrayElementAtIndex(i).objectReferenceValue = customerSprites[i];
        serialized.ApplyModifiedPropertiesWithoutUndo();

        Wire(screen,
            ("gameStatePrefab", AssetDatabase.LoadAssetAtPath<GameState>(GameStatePrefabPath)),
            ("room", room),
            ("customerPrefab", customerPrefab.GetComponent<Image>()),
            ("queueText", queueText),
            ("requestButton", requestButton),
            ("cushion", cushion),
            ("dialogue", dialogue),
            ("questionRoot", question.gameObject),
            ("questionText", questionText),
            ("mapButton", mapButton));

        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), ScenePath);
        Debug.Log("Hub 씬 생성 완료");
    }

    // 화면 전체를 클릭 영역으로 덮고, 초상화 두 장(왼·오), 대사 상자, 이름표를 둔 비주얼노벨 대화창.
    static VisualNovelDialogue BuildDialogue(Transform canvas)
    {
        RectTransform root = NewBox("Dialogue", canvas, Color.clear);
        Place(root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        root.GetComponent<Image>().raycastTarget = true;
        var dialogue = root.gameObject.AddComponent<VisualNovelDialogue>();

        Image left = Portrait("LeftPortrait", root, 0f, 100f);
        Image right = Portrait("RightPortrait", root, 1f, -100f);

        RectTransform box = NewBox("Box", root, Panel);
        Place(box, Vector2.zero, new Vector2(1, 0), new Vector2(20, 12), new Vector2(-20, 102));
        RectTransform nameplate = NewBox("Nameplate", box, new Color(0.45f, 0.15f, 0.2f));
        nameplate.anchorMin = nameplate.anchorMax = new Vector2(0, 1);
        nameplate.pivot = new Vector2(0, 0.5f);
        nameplate.sizeDelta = new Vector2(100, 22);
        nameplate.anchoredPosition = new Vector2(10, 0);
        TMP_Text nameText = NewText("Text", nameplate, 12, TextAlignmentOptions.Center);
        TMP_Text body = NewText("Body", box, 12, TextAlignmentOptions.TopLeft);
        Place(body.rectTransform, Vector2.zero, Vector2.one, new Vector2(14, 10), new Vector2(-14, -18));

        Wire(dialogue,
            ("leftPortrait", left),
            ("rightPortrait", right),
            ("nameplate", nameplate),
            ("nameText", nameText),
            ("bodyText", body));
        SetSpeakers(dialogue, ("의뢰인", "portrait_client.png", false), ("무당", "portrait_shaman.png", true));
        return dialogue;
    }

    // 아래 가운데를 기준으로 서는 초상화 자리. 크기는 대사 때 그림 원본 크기로 바뀐다.
    static Image Portrait(string name, Transform parent, float anchorX, float x)
    {
        RectTransform rect = NewBox(name, parent, Color.white);
        rect.anchorMin = rect.anchorMax = new Vector2(anchorX, 0);
        rect.pivot = new Vector2(0.5f, 0);
        rect.sizeDelta = new Vector2(128, 160);
        rect.anchoredPosition = new Vector2(x, 80);
        return rect.GetComponent<Image>();
    }

    // 화자 이름, 초상화 파일, 오른쪽 여부를 대화창 speakers 목록에 넣는다.
    static void SetSpeakers(VisualNovelDialogue dialogue, params (string name, string file, bool rightSide)[] speakers)
    {
        var serialized = new SerializedObject(dialogue);
        var list = serialized.FindProperty("speakers");
        list.arraySize = speakers.Length;
        for (int i = 0; i < speakers.Length; i++)
        {
            var element = list.GetArrayElementAtIndex(i);
            element.FindPropertyRelative("name").stringValue = speakers[i].name;
            element.FindPropertyRelative("portrait").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>($"{ArtFolder}/{speakers[i].file}");
            element.FindPropertyRelative("rightSide").boolValue = speakers[i].rightSide;
        }
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    // 의뢰 대사가 끝난 뒤 질문을 크게 보여 주는 패널과 지도 펼치기 버튼.
    static RectTransform BuildQuestion(Transform canvas, out TMP_Text questionText, out Button mapButton)
    {
        RectTransform root = NewBox("Question", canvas, Panel);
        Place(root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-280, -130), new Vector2(280, 110));
        root.GetComponent<Image>().raycastTarget = true;
        questionText = NewText("Text", root, 24, TextAlignmentOptions.Center);
        questionText.color = new Color(1f, 0.87f, 0.5f);
        Place(questionText.rectTransform, Vector2.zero, Vector2.one, new Vector2(20, 60), new Vector2(-20, -16));
        mapButton = NewButton("MapButton", root, "지도 펼치기", new Vector2(0.5f, 0), new Vector2(0, 32));
        return root;
    }

    // 화면 중심 기준 position에 그림을 원본 크기로 놓는다. 그림 파일이 없으면 fallbackSize 단색 상자로 둔다.
    static Image ArtImage(string name, Transform parent, string file, Vector2 position, Vector2 fallbackSize)
    {
        RectTransform rect = NewBox(name, parent, Placeholder);
        var center = new Vector2(0.5f, 0.5f);
        rect.anchorMin = rect.anchorMax = center;
        rect.sizeDelta = fallbackSize;
        rect.anchoredPosition = position;

        var image = rect.GetComponent<Image>();
        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{ArtFolder}/{file}");
        if (sprite == null) return image;
        image.sprite = sprite;
        image.color = Color.white;
        image.SetNativeSize();
        return image;
    }
}
