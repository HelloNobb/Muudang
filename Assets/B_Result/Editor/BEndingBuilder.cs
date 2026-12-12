using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static BUiPrefabBuilder;

// 엔딩의 "다음 날 아침, 무우당 앞" 풍경을 만든다: 줄 선 손님, 지붕 위 유령, 고양이, 후일담.
// 좌표는 640×360 화면의 왼쪽 아래에서 잰 픽셀이다. 캐릭터 그림은 A가 만든 것을 그대로 쓴다.
internal static class BEndingBuilder
{
    const string Hub = "Assets/A_Explore/Art/Hub";

    // 판정별 후일담. Verdict 순서(모름, 거짓, 팩트, 근거+팩트). TODO(기획)
    static readonly string[] Epilogues =
    {
        "의뢰인은 고개를 갸웃하며 돌아갔다.\n무우당 앞은 오늘도 한산하다.",
        "부부는 크게 다퉜고, 가방 이야기는 끝내 묻혔다.\n무우당에는 발길이 끊겼다.",
        "부부는 화해했다. 가방 일은 한참 뒤에야 들통났다.\n용하다는 소문이 조금 났다.",
        "가방은 감쪽같이 돌아왔고, 부부가 인사를 왔다.\n소문을 듣고 아침부터 줄이 늘어섰다.",
    };

    internal static void AddStreet(Transform canvas, EndingScreen screen)
    {
        // 손님은 문 앞에서 왼쪽으로 줄을 선다. 문을 보고 서 있어서 뒷모습 그림을 쓴다.
        screen.customers = new Image[5];
        for (int i = 0; i < screen.customers.Length; i++)
        {
            Image customer = Picture("Customer", canvas, $"{Hub}/customer_{2 + i % 2}.png", new Vector2(446 - i * 30, 30 - i % 2 * 3));
            Bob(customer, 1f, 2.4f + i * 0.3f);
            screen.customers[i] = customer;
        }

        screen.ghost = Picture("Ghost", canvas, $"{Hub}/ghost.png", new Vector2(524, 236)); // 지붕 위
        Bob(screen.ghost, 3f, 3.2f);

        TitleCat cat = BTitleBuilder.AddCat(canvas);
        ((RectTransform)cat.transform).anchoredPosition = new Vector2(612, 26); // 오른쪽에서 걸어 들어온다
        cat.firstStop = 540;

        // 후일담 자막. 통계 상자와 처음으로 버튼 사이에 둔다.
        RectTransform plate = NewBox("Epilogue", canvas, Plum);
        var image = plate.GetComponent<Image>();
        image.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/B_Result/Art/bubble.png");
        image.type = Image.Type.Sliced;
        Place(plate, new Vector2(0, 1), new Vector2(0, 1), new Vector2(20, -180), new Vector2(344, -134));
        screen.epilogueText = NewText("Text", plate, 12, TextAlignmentOptions.Center);
        screen.epilogueText.color = Cream;
        screen.epilogues = Epilogues;
    }

    // 발끝 가운데를 position에 놓는 원본 크기 그림.
    static Image Picture(string name, Transform parent, string path, Vector2 position)
    {
        RectTransform rect = NewBox(name, parent, Color.white);
        var image = rect.GetComponent<Image>();
        image.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        image.SetNativeSize();
        rect.anchorMin = rect.anchorMax = Vector2.zero;
        rect.pivot = new Vector2(0.5f, 0);
        rect.anchoredPosition = position;
        return image;
    }

    static void Bob(Image image, float amplitude, float period)
    {
        var bob = new SerializedObject(image.gameObject.AddComponent<FloatBob>());
        bob.FindProperty("amplitude").floatValue = amplitude;
        bob.FindProperty("period").floatValue = period;
        bob.ApplyModifiedPropertiesWithoutUndo();
    }
}
