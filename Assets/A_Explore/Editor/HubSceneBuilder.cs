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
        BuildNow();
    }

    internal static void BuildNow()
    {
        Image customer = ArtImage("Customer", null, "customer_1.png", Vector2.zero, new Vector2(32, 48));
        Breathe(customer, 1.2f);
        var customerPrefab = SavePrefab(customer.gameObject);

        Transform canvas = NewScene();
        var screen = canvas.gameObject.AddComponent<HubScreen>();

        RectTransform room = ArtImage("Room", canvas, "room.png", Vector2.zero, new Vector2(640, 360)).rectTransform;
        Bob(ArtImage("Ghost", room, "ghost.png", new Vector2(0, 110), new Vector2(40, 48)), 3f, 2f);
        Breathe(ArtImage("Shaman", room, "shaman.png", new Vector2(0, 50), new Vector2(48, 48)), 1.2f);
        ArtImage("SmallTable", room, "small_table.png", new Vector2(0, 18), new Vector2(40, 16));
        ArtImage("Bubble", room, "bubble.png", new Vector2(36, 72), new Vector2(28, 18));
        RectTransform cushion = ArtImage("Cushion", room, "cushion.png", new Vector2(0, -50), new Vector2(32, 16)).rectTransform;

        Button requestButton = NewButton("RequestButton", canvas, "의뢰받기", new Vector2(0.5f, 0.5f), new Vector2(255, -80));
        TMP_Text queueText = NewText("QueueText", canvas, 12, TextAlignmentOptions.Center);
        queueText.gameObject.AddComponent<Outline>();
        Place(queueText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(195, -120), new Vector2(315, -100));

        RectTransform requestView = ArtImage("RequestView", canvas, "request_room.png", Vector2.zero, new Vector2(640, 360)).rectTransform;
        Breathe(ArtImage("Client", requestView, "portrait_client.png", new Vector2(0, 0), new Vector2(128, 160)), 1.4f); // 아래 끝이 탁자 뒤에 숨도록 둔다
        ArtImage("Table", requestView, "request_table.png", new Vector2(0, -120), new Vector2(640, 120));
        RectTransform note = ArtImage("Note", requestView, "note.png", new Vector2(220, 110), new Vector2(120, 64)).rectTransform;
        TMP_Text noteText = NewText("Text", note, 12, TextAlignmentOptions.Center);
        noteText.color = new Color(0.2f, 0.12f, 0.14f);
        Place(noteText.rectTransform, Vector2.zero, Vector2.one, new Vector2(8, 8), new Vector2(-8, -8));
        Image ghost = ArtImage("Ghost", requestView, "ghost.png", new Vector2(-200, -20), new Vector2(40, 48));
        TypingDialogue dialogue = BuildDialogue(requestView);

        PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(HudPrefabPath), canvas);
        ScreenFader fader = NewFader(canvas);

        var customerSprites = AssetDatabase.FindAssets("customer_ t:Sprite", new[] { ArtFolder })
            .Select(guid => AssetDatabase.LoadAssetAtPath<Sprite>(AssetDatabase.GUIDToAssetPath(guid))).ToArray();
        var serialized = new SerializedObject(screen);
        var spritesProperty = serialized.FindProperty("customerSprites");
        spritesProperty.arraySize = customerSprites.Length;
        for (int i = 0; i < customerSprites.Length; i++) spritesProperty.GetArrayElementAtIndex(i).objectReferenceValue = customerSprites[i];
        serialized.ApplyModifiedPropertiesWithoutUndo();

        Wire(screen,
            ("gameStatePrefab", AssetDatabase.LoadAssetAtPath<GameState>(GameStatePrefabPath)),
            ("fader", fader),
            ("room", room),
            ("customerPrefab", customerPrefab.GetComponent<Image>()),
            ("queueText", queueText),
            ("requestButton", requestButton),
            ("cushion", cushion),
            ("requestView", requestView.gameObject),
            ("dialogue", dialogue),
            ("note", note),
            ("noteText", noteText),
            ("ghost", ghost));
        WireSprites(screen, "clientWalkBackFrames", MiniArtFolder, "client_walk_back_");

        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), ScenePath);
        Debug.Log("Hub 씬 생성 완료");
    }

    // 화면 전체를 클릭 영역으로 덮고, 아래쪽에 말하는 사람 얼굴·이름표·대사를 담은 대사창을 둔다.
    internal static TypingDialogue BuildDialogue(Transform parent)
    {
        RectTransform root = NewBox("Dialogue", parent, Color.clear);
        Place(root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        root.GetComponent<Image>().raycastTarget = true;
        var dialogue = root.gameObject.AddComponent<TypingDialogue>();

        RectTransform box = NewBox("Box", root, Color.white);
        Skin(box, "dialogue_box");
        Place(box, Vector2.zero, new Vector2(1, 0), new Vector2(20, 12), new Vector2(-20, 104));
        RectTransform face = NewBox("Face", box, Color.white); // 얼굴 그림 80×96, 대사창 위로 조금 삐져나온다
        Place(face, Vector2.zero, Vector2.zero, new Vector2(10, 2), new Vector2(90, 98));
        RectTransform nameplate = NewBox("Nameplate", box, Color.white);
        Skin(nameplate, "nameplate_crimson");
        Place(nameplate, new Vector2(0, 1), new Vector2(0, 1), new Vector2(100, -10), new Vector2(204, 12));
        TMP_Text nameText = NewText("Text", nameplate, 12, TextAlignmentOptions.Center);
        nameText.color = Cream;
        TMP_Text body = NewText("Body", box, 12, TextAlignmentOptions.TopLeft);
        body.color = Cream;
        Place(body.rectTransform, Vector2.zero, Vector2.one, new Vector2(104, 12), new Vector2(-16, -20));

        Wire(dialogue,
            ("face", face.GetComponent<Image>()),
            ("nameplate", nameplate.gameObject),
            ("nameText", nameText),
            ("bodyText", body));
        SetSpeakers(dialogue, ("의뢰인", "face_client.png"), ("무당", "face_shaman.png"));
        return dialogue;
    }

    // 그림에 위아래 움직임을 붙인다. amplitude는 기준 픽셀, period는 한 번 오르내리는 초.
    static void Bob(Image image, float amplitude, float period, bool stepped = false)
    {
        var serialized = new SerializedObject(image.gameObject.AddComponent<FloatBob>());
        serialized.FindProperty("amplitude").floatValue = amplitude;
        serialized.FindProperty("period").floatValue = period;
        serialized.FindProperty("stepped").boolValue = stepped;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    // 사람 숨쉬기: 1픽셀 아래로 내려갔다 오는 두 프레임. period는 두 프레임을 한 번 도는 초.
    static void Breathe(Image image, float period) => Bob(image, 1f, period, true);

    // 화자 이름과 얼굴 그림을 대사창 speakers 목록에 넣는다.
    static void SetSpeakers(TypingDialogue dialogue, params (string name, string file)[] speakers)
    {
        var serialized = new SerializedObject(dialogue);
        var list = serialized.FindProperty("speakers");
        list.arraySize = speakers.Length;
        for (int i = 0; i < speakers.Length; i++)
        {
            var element = list.GetArrayElementAtIndex(i);
            element.FindPropertyRelative("name").stringValue = speakers[i].name;
            element.FindPropertyRelative("face").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>($"{ArtFolder}/{speakers[i].file}");
        }
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    // 화면 중심 기준 position에 그림을 원본 크기로 놓는다. 그림 파일이 없으면 fallbackSize 단색 상자로 둔다.
    internal static Image ArtImage(string name, Transform parent, string file, Vector2 position, Vector2 fallbackSize)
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
