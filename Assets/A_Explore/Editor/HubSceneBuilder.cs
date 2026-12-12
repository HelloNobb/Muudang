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
            ("cushion", cushion));

        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), ScenePath);
        Debug.Log("Hub 씬 생성 완료");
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
