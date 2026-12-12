using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

// B 담당 UI 부품 프리팹을 만든다. 다시 실행하면 같은 경로에 덮어쓴다(GUID 유지, 손으로 고친 내용은 사라짐).
public static class BUiPrefabBuilder
{
    const string Folder = "Assets/B_Result/Prefabs";
    static readonly Color Panel = new Color(0.12f, 0.10f, 0.16f, 0.95f);
    static readonly Color Placeholder = new Color(0.45f, 0.42f, 0.52f);

    [MenuItem("Tools/Jam/B/UI 프리팹 생성")]
    public static void Build()
    {
        // 폰트가 없으면 한글이 깨지는 프리팹이 만들어지므로 멈춘다.
        TMP_Settings settings = TMP_Settings.LoadDefaultSettings();
        if (settings == null || TMP_Settings.defaultFontAsset == null || !TMP_Settings.defaultFontAsset.HasCharacter('한', true, true))
        {
            Debug.LogError("TMP 기본 폰트에 한글이 없다. 한글 폰트를 TMP Settings의 Default Font Asset으로 먼저 지정할 것.");
            return;
        }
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
        RectTransform root = NewBox("DialogueBox", null, Panel);
        root.gameObject.GetComponent<Image>().raycastTarget = true;
        Place(root, new Vector2(0, 0), new Vector2(1, 0), new Vector2(60, 40), new Vector2(-60, 320));

        RectTransform speaker = NewBox("Speaker", root, new Color(0.45f, 0.15f, 0.2f));
        Place(speaker, new Vector2(0, 1), new Vector2(0, 1), new Vector2(30, -35), new Vector2(330, 35));

        var box = root.gameObject.AddComponent<DialogueBox>();
        box.speakerRoot = speaker.gameObject;
        box.speakerText = NewText("Text", speaker, 34, TextAlignmentOptions.Center);
        box.bodyText = NewText("Body", root, 38, TextAlignmentOptions.TopLeft);
        Place(box.bodyText.rectTransform, Vector2.zero, Vector2.one, new Vector2(40, 30), new Vector2(-40, -55));
        return root.gameObject;
    }

    static GameObject BuildCard()
    {
        RectTransform root = NewBox("Card", null, new Color(0.93f, 0.89f, 0.8f));
        root.sizeDelta = new Vector2(220, 280);
        root.gameObject.GetComponent<Image>().raycastTarget = true;
        root.gameObject.AddComponent<CanvasGroup>();

        var card = root.gameObject.AddComponent<DraggableCard>();
        RectTransform picture = NewBox("Image", root, Placeholder);
        Place(picture, Vector2.zero, Vector2.one, new Vector2(10, 100), new Vector2(-10, -10));
        card.image = picture.GetComponent<Image>();
        card.image.preserveAspect = true;

        card.titleText = NewText("Title", root, 26, TextAlignmentOptions.Center);
        card.titleText.color = Color.black;
        Place(card.titleText.rectTransform, Vector2.zero, new Vector2(1, 0), new Vector2(10, 5), new Vector2(-10, 95));
        return root.gameObject;
    }

    static GameObject BuildSlot()
    {
        RectTransform root = NewBox("CardSlot", null, new Color(1, 1, 1, 0.15f));
        root.sizeDelta = new Vector2(240, 300);
        root.gameObject.GetComponent<Image>().raycastTarget = true;
        root.gameObject.AddComponent<CardSlot>();
        return root.gameObject;
    }

    // 화면 위에 붙는 수치 막대.
    static GameObject BuildHud()
    {
        RectTransform root = NewBox("Hud", null, Panel);
        Place(root, new Vector2(0, 1), Vector2.one, new Vector2(0, -70), Vector2.zero);
        var layout = root.gameObject.AddComponent<HorizontalLayoutGroup>();
        layout.padding = new RectOffset(40, 40, 0, 0);
        layout.childControlWidth = layout.childControlHeight = true; // 코드로 붙이면 꺼져 있어 글자 폭이 0이 된다.

        var hud = root.gameObject.AddComponent<Hud>();
        hud.moneyText = NewText("Money", root, 32, TextAlignmentOptions.Left);
        hud.reputationText = NewText("Reputation", root, 32, TextAlignmentOptions.Left);
        hud.trustText = NewText("Trust", root, 32, TextAlignmentOptions.Left);
        hud.spiritText = NewText("Spirit", root, 32, TextAlignmentOptions.Right);
        return root.gameObject;
    }

    // 단색 사각형. 클릭·드롭을 받을 것만 raycastTarget을 켠다.
    static RectTransform NewBox(string name, Transform parent, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var image = go.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return (RectTransform)go.transform;
    }

    // 부모를 꽉 채우는 글자.
    static TMP_Text NewText(string name, Transform parent, float size, TextAlignmentOptions alignment)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var text = go.AddComponent<TextMeshProUGUI>();
        text.fontSize = size;
        text.alignment = alignment;
        text.raycastTarget = false;
        Place(text.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        return text;
    }

    // 앵커와 여백을 한 번에 지정한다.
    static void Place(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
    {
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;
    }

    static void Save(GameObject go)
    {
        PrefabUtility.SaveAsPrefabAsset(go, $"{Folder}/{go.name}.prefab");
        Object.DestroyImmediate(go);
    }
}
