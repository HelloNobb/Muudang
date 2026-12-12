using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static BUiPrefabBuilder;

// 홀로 장면 카드 프리팹(176×246)과 홀로 재질을 만든다. Explore·Result 빌더가 부른다. 다시 실행하면 덮어쓴다(GUID 유지).
public static class HoloCardBuilder
{
    const string MaterialPath = "Assets/A_Explore/Art/HoloFoil.mat";
    const string BackEmblemPath = "Assets/A_Explore/Art/Hub/face_ghost.png";
    static readonly Vector2 CardSize = new Vector2(176, 246);
    static readonly Color Gold = new Color32(255, 211, 122, 255);
    static readonly Color Lavender = new Color32(222, 200, 236, 255);

    // 카드 프리팹을 만들어 저장하고 프리팹의 HoloCard를 돌려준다.
    internal static HoloCard BuildPrefab()
    {
        Material foil = FoilMaterial();
        var root = NewRect("HoloCard", null);
        root.sizeDelta = CardSize;
        var card = root.gameObject.AddComponent<HoloCard>();
        var body = NewRect("Body", root);
        body.sizeDelta = CardSize;

        // 앞면: 금테 → 라벤더 바탕 → 제목 띠 → 그림 창 → 설명 상자 → 번쩍 판
        var front = Stretch(NewRect("Front", body));
        Image border = Stretch(NewBox("Border", front, Gold)).GetComponent<Image>();
        Inset(NewBox("Inner", front, Lavender), 5);
        RectTransform titleBar = Band(NewBox("TitleBar", front, Plum), -9, -27);
        TMP_Text title = NewText("Title", titleBar, 12, TextAlignmentOptions.Center);
        title.color = Yellow;
        RectTransform pictureFrame = NewBox("PictureFrame", front, Ink);
        Place(pictureFrame, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-82, -155), new Vector2(82, -31)); // 그림 + 테두리 2픽셀
        var picture = NewBox("Picture", pictureFrame, Color.white).GetComponent<Image>();
        picture.rectTransform.sizeDelta = new Vector2(160, 120); // 장면 그림 원본 크기
        RectTransform descriptionBox = NewBox("DescriptionBox", front, Plum);
        Place(descriptionBox, Vector2.zero, Vector2.one, new Vector2(9, 9), new Vector2(-9, -159));
        TMP_Text description = NewText("Description", descriptionBox, 12, TextAlignmentOptions.TopLeft);
        description.color = Cream;
        Place(description.rectTransform, Vector2.zero, Vector2.one, new Vector2(6, 4), new Vector2(-6, -4));
        Image flash = Stretch(NewBox("Flash", front, Color.clear)).GetComponent<Image>();

        // 뒷면: 금테 → 짙은 바탕 → 유령 문양과 이름
        var back = Stretch(NewRect("Back", body));
        Image backBorder = Stretch(NewBox("Border", back, Gold)).GetComponent<Image>();
        Inset(NewBox("Inner", back, Plum), 5);
        var emblem = NewBox("Emblem", back, Color.white).GetComponent<Image>();
        emblem.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(BackEmblemPath);
        if (emblem.sprite != null) emblem.SetNativeSize();
        emblem.rectTransform.anchoredPosition = new Vector2(0, 12);
        TMP_Text backName = NewText("Name", back, 12, TextAlignmentOptions.Center);
        backName.text = "무우당";
        backName.color = Yellow;
        Place(backName.rectTransform, new Vector2(0, 0.5f), new Vector2(1, 0.5f), new Vector2(0, -60), new Vector2(0, -44));
        back.gameObject.SetActive(false);

        Graphic[] foils = { border, picture, backBorder };
        foreach (Graphic graphic in foils) graphic.material = foil;

        ExploreSceneBuilder.Wire(card,
            ("body", body),
            ("front", front.gameObject),
            ("back", back.gameObject),
            ("picture", picture),
            ("title", title),
            ("description", description),
            ("flash", flash));
        var serialized = new SerializedObject(card);
        var foilsProperty = serialized.FindProperty("foils");
        foilsProperty.arraySize = foils.Length;
        for (int i = 0; i < foils.Length; i++) foilsProperty.GetArrayElementAtIndex(i).objectReferenceValue = foils[i];
        serialized.ApplyModifiedPropertiesWithoutUndo();

        return ExploreSceneBuilder.SavePrefab(root.gameObject).GetComponent<HoloCard>();
    }

    // Jam/HoloFoil 셰이더 재질을 불러오고, 없으면 만든다.
    static Material FoilMaterial()
    {
        var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
        if (material != null) return material;
        material = new Material(Shader.Find("Jam/HoloFoil"));
        AssetDatabase.CreateAsset(material, MaterialPath);
        return material;
    }

    static RectTransform Stretch(RectTransform rect)
    {
        Place(rect, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        return rect;
    }

    static void Inset(RectTransform rect, float margin) =>
        Place(rect, Vector2.zero, Vector2.one, new Vector2(margin, margin), new Vector2(-margin, -margin));

    // 카드 위쪽에서 top~bottom(음수, 위 끝 기준) 사이를 좌우 9픽셀 안쪽으로 채우는 띠.
    static RectTransform Band(RectTransform rect, float top, float bottom)
    {
        Place(rect, new Vector2(0, 1), Vector2.one, new Vector2(9, bottom), new Vector2(-9, top));
        return rect;
    }
}
