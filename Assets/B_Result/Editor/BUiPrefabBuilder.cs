using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

// B 담당 UI 부품 프리팹을 만든다. 다시 실행하면 같은 경로에 덮어쓴다(GUID 유지, 손으로 고친 내용은 사라짐).
// 모든 크기는 640×360 캔버스 기준 픽셀이다.
public static class BUiPrefabBuilder
{
    internal const string Folder = "Assets/B_Result/Prefabs";
    internal static readonly Color Panel = new Color(0.12f, 0.10f, 0.16f, 0.95f);
    internal static readonly Color Placeholder = new Color32(121, 102, 128, 255);

    // 공용 48색 팔레트에 있는 색. B 화면의 상자와 글자는 이 색만 쓴다.
    internal static readonly Color Ink = new Color32(54, 46, 70, 255);
    internal static readonly Color Cream = new Color32(255, 246, 230, 255);
    internal static readonly Color Yellow = new Color32(255, 211, 122, 255);
    internal static readonly Color Plum = new Color32(40, 36, 52, 255);
    internal static readonly Color Slot = new Color32(106, 90, 136, 255);

    [MenuItem("Tools/Jam/B/UI 프리팹 생성")]
    public static void Build()
    {
        if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/B_Result", "Prefabs");

        Save(BuildDialogueBox());
        Save(BuildCard());
        Save(BuildSlot());
        Save(BuildHud());
        AssetDatabase.SaveAssets();
        Debug.Log($"UI 프리팹 4개를 {Folder}에 만들었다.");
    }

    // 화면 아래에 붙는 대사 상자.
    static GameObject BuildDialogueBox()
    {
        RectTransform root = NewBox("DialogueBox", null, Plum);
        Round(root);
        root.GetComponent<Image>().raycastTarget = true;
        Place(root, Vector2.zero, new Vector2(1, 0), new Vector2(20, 12), new Vector2(-20, 102));

        RectTransform speaker = NewBox("Speaker", root, Yellow);
        Round(speaker);
        Place(speaker, new Vector2(0, 1), new Vector2(0, 1), new Vector2(10, -11), new Vector2(110, 11));

        var box = root.gameObject.AddComponent<DialogueBox>();
        box.speakerRoot = speaker.gameObject;
        box.speakerText = NewText("Text", speaker, 12, TextAlignmentOptions.Center);
        box.speakerText.color = Ink;
        box.bodyText = NewText("Body", root, 12, TextAlignmentOptions.TopLeft);
        box.bodyText.color = Cream;
        Place(box.bodyText.rectTransform, Vector2.zero, Vector2.one, new Vector2(14, 10), new Vector2(-14, -18));
        return root.gameObject;
    }

    static GameObject BuildCard()
    {
        RectTransform root = NewBox("Card", null, Cream);
        Round(root);
        root.sizeDelta = new Vector2(72, 92);
        root.GetComponent<Image>().raycastTarget = true;
        root.gameObject.AddComponent<CanvasGroup>();

        // 그림을 줄이면 픽셀 크기가 섞이므로, 원본 크기의 가운데만 창으로 보여준다.
        RectTransform window = NewRect("Window", root);
        Place(window, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-33, -57), new Vector2(33, -3));
        window.gameObject.AddComponent<RectMask2D>();

        var card = root.gameObject.AddComponent<DraggableCard>();
        RectTransform picture = NewBox("Image", window, Placeholder);
        picture.sizeDelta = new Vector2(66, 54);
        card.image = picture.GetComponent<Image>();

        card.titleText = NewText("Title", root, 12, TextAlignmentOptions.Center);
        card.titleText.color = Ink;
        Place(card.titleText.rectTransform, Vector2.zero, new Vector2(1, 0), new Vector2(2, 1), new Vector2(-2, 34));
        return root.gameObject;
    }

    static GameObject BuildSlot()
    {
        RectTransform root = NewBox("CardSlot", null, Slot);
        Round(root);
        root.sizeDelta = new Vector2(80, 100);
        root.GetComponent<Image>().raycastTarget = true;
        root.gameObject.AddComponent<CardSlot>();
        return root.gameObject;
    }

    // 화면 위에 붙는 수치 막대.
    static GameObject BuildHud()
    {
        RectTransform root = NewBox("Hud", null, Panel);
        Place(root, new Vector2(0, 1), Vector2.one, new Vector2(0, -22), Vector2.zero);
        var layout = root.gameObject.AddComponent<HorizontalLayoutGroup>();
        layout.padding = new RectOffset(12, 12, 0, 0);
        layout.childControlWidth = layout.childControlHeight = true; // 코드로 붙이면 꺼져 있어 글자 폭이 0이 된다.

        var hud = root.gameObject.AddComponent<Hud>();
        hud.moneyText = NewText("Money", root, 12, TextAlignmentOptions.Left);
        hud.reputationText = NewText("Reputation", root, 12, TextAlignmentOptions.Left);
        hud.trustText = NewText("Trust", root, 12, TextAlignmentOptions.Left);
        hud.spiritText = NewText("Spirit", root, 12, TextAlignmentOptions.Right);
        return root.gameObject;
    }

    internal static RectTransform NewRect(string name, Transform parent)
    {
        var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        rect.SetParent(parent, false);
        return rect;
    }

    // 단색 사각형. 클릭·드롭을 받을 것만 raycastTarget을 켠다.
    internal static RectTransform NewBox(string name, Transform parent, Color color)
    {
        RectTransform rect = NewRect(name, parent);
        var image = rect.gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return rect;
    }

    // 사각형을 모서리가 둥근 상자로 바꾼다. 색은 Image.color로 정한다.
    internal static void Round(RectTransform rect)
    {
        var image = rect.GetComponent<Image>();
        image.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/B_Result/Art/bubble.png");
        image.type = Image.Type.Sliced;
    }

    // 부모를 꽉 채우는 글자. 기본 폰트 Galmuri11 때문에 size는 12의 배수로만 쓴다.
    internal static TMP_Text NewText(string name, Transform parent, float size, TextAlignmentOptions alignment)
    {
        var text = NewRect(name, parent).gameObject.AddComponent<TextMeshProUGUI>();
        text.fontSize = size;
        text.alignment = alignment;
        text.raycastTarget = false;
        Place(text.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        return text;
    }

    // 앵커와 여백을 한 번에 지정한다.
    internal static void Place(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
    {
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;
    }

    internal static void Save(GameObject go)
    {
        PrefabUtility.SaveAsPrefabAsset(go, $"{Folder}/{go.name}.prefab");
        Object.DestroyImmediate(go);
    }
}
