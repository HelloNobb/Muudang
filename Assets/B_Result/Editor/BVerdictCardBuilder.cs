using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static BUiPrefabBuilder;

internal static class BVerdictCardBuilder
{
    internal static VerdictCard Build()
    {
        var root = NewBox("VerdictCard", null, Color.clear);
        root.sizeDelta = new Vector2(118, 164);
        root.GetComponent<Image>().raycastTarget = true;
        root.gameObject.AddComponent<CanvasGroup>();
        var view = root.gameObject.AddComponent<VerdictCard>();
        view.faces = BSceneBuilder.NewPanel("Faces", root);
        var holo = AssetDatabase.LoadAssetAtPath<HoloCard>("Assets/A_Explore/Prefab/HoloCard.prefab");
        view.front = (HoloCard)PrefabUtility.InstantiatePrefab(holo, view.faces);
        const float frontScale = 2f / 3f;
        view.front.transform.localScale = Vector3.one * frontScale;

        // 홀로 그림만 기울이고, 글자는 축소를 상쇄한 별도 레이어에 그린다.
        var labels = NewRect("Labels", view.front.transform);
        labels.sizeDelta = root.sizeDelta;
        labels.localScale = Vector3.one / frontScale;
        var binding = new SerializedObject(view.front);
        ReplaceLabel("title", Line(labels, "Title", 4, 20, Yellow));
        var description = Line(labels, "Description", 105, 159, Cream);
        description.fontSize = 10;
        description.lineSpacing = -3f * 100f / description.fontSize;
        ReplaceLabel("description", description);
        binding.ApplyModifiedPropertiesWithoutUndo();

        var back = NewBox("Truth", view.faces, Yellow);
        view.back = back;
        back.sizeDelta = root.sizeDelta;
        back.GetComponent<Image>().material = AssetDatabase.LoadAssetAtPath<Material>("Assets/A_Explore/Art/HoloFoil.mat");
        var inner = NewBox("Inner", back, Plum);
        Place(inner, Vector2.zero, Vector2.one, Vector2.one * 3, Vector2.one * -3);
        Skin(inner, "panel_frame");

        view.title = Line(back, "Title", 7, 23, Yellow);
        view.itemImage = NewBox("Item", back, Color.white).GetComponent<Image>();
        view.itemImage.rectTransform.anchoredPosition = new Vector2(0, 37);

        var badge = NewBox("Badge", back, Color.white);
        badge.sizeDelta = new Vector2(68, 16);
        badge.anchoredPosition = new Vector2(0, 6);
        Round(badge);
        view.badge = badge.GetComponent<Image>();
        view.category = NewText("Category", badge, 12, TextAlignmentOptions.Center);
        view.category.color = Ink;
        view.hintColor = new Color32(189, 229, 130, 255);
        view.fakeColor = new Color32(255, 151, 161, 255);
        view.neutralColor = Yellow;

        view.explanation = Line(back, "Explanation", 88, 156, Cream);
        view.explanation.fontSize = 10;
        view.explanation.lineSpacing = 10;
        back.gameObject.SetActive(false);

        view.truths = new[]
        {
            Truth("shirt", "립스틱 같던 건\n커피 얼룩이었다.\n가방에 쏟을 때\n소매에도 튀었다."),
            Truth("laundry_basket", "주차 영수증 덕에\n커피를 쏟은 밤\n9시 40분 영상을\n찾을 수 있었다."),
            Truth("husband_drawer", "아내가 쓰던 것과\n같은 향수였다.\n남편이 아내 몰래\n준비한 선물이다."),
            Truth("shopping_bag", "남편은 수선실\n대표 김서연에게\n가방을 빨리 고쳐\n달라고 빌었다."),
            Truth("navigation", "밤마다 찾아간\n‘서연’은 가방을\n맡긴 수선실의\n이름이었다."),
            Truth("blackbox", "조수석에 놓인\n아내의 흰 가방에\n남편이 커피를\n쏟고 말았다."),
            Truth("monitor", "수선실에 전화할\n시각을 적었다.\n메모만 봐서는\n용건을 몰랐다."),
            Truth("desk_drawer", "80만 원을 받은\n김서연의 명함엔\n명품 수선실\n대표라고 적혔다."),
            Truth("coat_pocket", "견적서에 적힌\n80만 원은 아내의\n흰 가방을 고친\n특급 수선비였다.")
        };
        Save(root.gameObject);
        return AssetDatabase.LoadAssetAtPath<VerdictCard>($"{Folder}/VerdictCard.prefab");

        void ReplaceLabel(string field, TMP_Text replacement)
        {
            var reference = binding.FindProperty(field);
            ((TMP_Text)reference.objectReferenceValue).gameObject.SetActive(false);
            reference.objectReferenceValue = replacement;
        }
    }

    static TMP_Text Line(Transform parent, string name, int top, int bottom, Color color)
    {
        var text = NewText(name, parent, 12, TextAlignmentOptions.Center);
        text.color = color;
        Place(text.rectTransform, Vector2.up, Vector2.one, new Vector2(8, -bottom), new Vector2(-8, -top));
        return text;
    }

    static VerdictCard.Truth Truth(string id, string text)
    {
        string path = $"Assets/_Shared/Data/Episodes/Ep1/Card_{id}.asset";
        var card = AssetDatabase.LoadAssetAtPath<SceneCardData>(path);
        if (card == null) throw new System.InvalidOperationException(path);
        string itemPath = $"Assets/A_Explore/Art/Objects/{id}.png";
        var item = AssetDatabase.LoadAssetAtPath<Sprite>(itemPath);
        if (item == null) throw new System.InvalidOperationException(itemPath);
        return new VerdictCard.Truth { card = card, item = item, text = text };
    }
}
