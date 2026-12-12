using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static BUiPrefabBuilder;

// Explore 씬에서 쓰는 지도 프리팹을 만든다. 다시 실행하면 같은 경로에 덮어쓴다(GUID 유지).
public static class BMapBuilder
{
    const string Art = "Assets/B_Result/Art";
    public const string MapPath = Folder + "/Map.prefab";
    static readonly Color Cream = new Color32(255, 246, 230, 255);
    static readonly Color Ink = new Color32(59, 44, 74, 255);
    const string Town = "Assets/A_Explore/Art/Explore";

    [MenuItem("Tools/Jam/B/지도 프리팹 생성 (덮어쓰기)")]
    public static void Build()
    {
        if (!Application.isBatchMode && System.IO.File.Exists(MapPath) && !EditorUtility.DisplayDialog("B 지도 프리팹 생성",
                "지도 프리팹을 새로 만들어 덮어쓴다. 프리팹에 직접 넣은 배경과 장소 그림은 사라진다.", "덮어쓰기", "취소")) return;

        BuildNow();
    }

    internal static void BuildNow()
    {
        Save(BuildBuilding());
        Save(BuildMap());
        AssetDatabase.SaveAssets();
    }

    static GameObject BuildBuilding()
    {
        // 밑변 가운데가 기준점이다. 그림이 없을 때의 크기는 96×64다.
        RectTransform root = NewBox("MapBuilding", null, Color.clear);
        root.GetComponent<Image>().raycastTarget = true;
        root.sizeDelta = new Vector2(96, 64);
        root.anchorMin = root.anchorMax = Vector2.zero;
        root.pivot = new Vector2(0.5f, 0);
        var building = root.gameObject.AddComponent<MapBuilding>();
        building.button = root.gameObject.AddComponent<Button>();
        building.button.transition = Selectable.Transition.None; // 흑백 카드와 도장으로 상태를 보여준다.
        building.emptyDoneColor = new Color(0.7f, 0.7f, 0.7f);

        RectTransform shadow = NewBox("Shadow", root, new Color(1f, 1f, 1f, 0.38f));
        shadow.GetComponent<Image>().sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{Art}/UI/fx_shadow.png");
        shadow.anchorMin = shadow.anchorMax = shadow.pivot = new Vector2(0.5f, 0.5f);
        shadow.sizeDelta = new Vector2(60, 12);
        shadow.anchoredPosition = new Vector2(0, 3);
        building.shadow = shadow;

        RectTransform picture = NewBox("Picture", root, Color.white);
        picture.sizeDelta = root.sizeDelta;
        picture.anchorMin = picture.anchorMax = picture.pivot = new Vector2(0.5f, 0);
        picture.anchoredPosition = Vector2.zero;
        building.picture = picture.GetComponent<Image>();
        var border = picture.gameObject.AddComponent<Outline>();
        border.effectColor = Cream;
        border.effectDistance = new Vector2(2, 2);
        border.enabled = false; // 단색 플레이스홀더일 때만 MapBuilding.Setup에서 켠다.
        building.placeholderText = NewText("Placeholder", picture, 24, TextAlignmentOptions.Center);
        building.placeholderText.color = Ink;

        RectTransform stamp = NewBox("Stamp", root, Color.white);
        stamp.GetComponent<Image>().sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{Art}/stamp.png");
        stamp.GetComponent<Image>().SetNativeSize();
        stamp.anchoredPosition = Vector2.zero;
        building.stamp = stamp.gameObject;

        RectTransform tag = NewBox("NameTag", root, Color.white);
        Skin(tag, "plate_tag");
        tag.anchorMin = tag.anchorMax = new Vector2(0.5f, 0);
        tag.pivot = new Vector2(0.5f, 1);
        tag.anchoredPosition = new Vector2(0, -2);
        var layout = tag.gameObject.AddComponent<HorizontalLayoutGroup>();
        layout.padding = new RectOffset(8, 8, 3, 4);
        layout.childControlWidth = layout.childControlHeight = true;
        var fitter = tag.gameObject.AddComponent<ContentSizeFitter>();
        fitter.horizontalFit = fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        building.nameText = NewText("Text", tag, 12, TextAlignmentOptions.Center);
        building.nameText.color = Ink;
        building.nameTag = tag.gameObject;
        return root.gameObject;
    }

    static GameObject BuildMap()
    {
        RectTransform root = NewBox("Map", null, Color.white);
        Place(root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        root.GetComponent<Image>().sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{Town}/town.png");
        var map = root.gameObject.AddComponent<MapView>();
        map.buildingPrefab = AssetDatabase.LoadAssetAtPath<MapBuilding>($"{Folder}/MapBuilding.prefab");
        map.area = NewRect("Buildings", root);
        Place(map.area, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        MapView.Place Pin(string id, int x, int y) => new MapView.Place
        {
            locationId = id, position = new Vector2(x, y),
            colorSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{Town}/pin_{id}.png")
        };
        map.places = new List<MapView.Place>
        {
            Pin("home", 122, 218), Pin("car", 376, 74), Pin("office", 518, 152)
        };
        return root.gameObject;
    }
}
