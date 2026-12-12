using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static BUiPrefabBuilder;

// Explore 씬에서 쓰는 지도와 페이드인 프리팹을 만든다. 다시 실행하면 같은 경로에 덮어쓴다(GUID 유지).
public static class BMapBuilder
{
    const string Art = "Assets/B_Result/Art";
    public const string MapPath = Folder + "/Map.prefab";
    public const string FadeInPath = Folder + "/FadeIn.prefab";
    static readonly Color Cream = new Color32(255, 246, 230, 255);
    static readonly Color Ink = new Color32(59, 44, 74, 255);
    static readonly Color Ground = new Color(0.42f, 0.42f, 0.42f);
    static readonly Color Road = new Color(0.58f, 0.58f, 0.58f);

    [MenuItem("Tools/Jam/B/지도 프리팹 생성 (덮어쓰기)")]
    public static void Build()
    {
        if (!Application.isBatchMode && System.IO.File.Exists(MapPath) && !EditorUtility.DisplayDialog("B 지도 프리팹 생성",
                "지도 프리팹을 새로 만들어 덮어쓴다. 프리팹에 직접 넣은 배경과 장소 그림은 사라진다.", "덮어쓰기", "취소")) return;

        Save(BuildBuilding());
        Save(BuildMap());
        Save(BuildFadeIn());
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

        RectTransform picture = NewBox("Picture", root, Color.white);
        picture.sizeDelta = root.sizeDelta;
        picture.anchorMin = picture.anchorMax = picture.pivot = new Vector2(0.5f, 0);
        picture.anchoredPosition = Vector2.zero;
        building.picture = picture.GetComponent<Image>();
        var border = picture.gameObject.AddComponent<Outline>();
        border.effectColor = Ink;
        border.effectDistance = new Vector2(2, 2);
        building.placeholderText = NewText("Placeholder", picture, 24, TextAlignmentOptions.Center);
        building.placeholderText.color = Ink;

        RectTransform stamp = NewBox("Stamp", root, Color.white);
        stamp.GetComponent<Image>().sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{Art}/stamp.png");
        stamp.GetComponent<Image>().SetNativeSize();
        stamp.anchoredPosition = new Vector2(22, -34); // 장소 이름이나 그림이 보이게 카드 모서리에 걸쳐 찍는다.
        building.stamp = stamp.gameObject;

        RectTransform tag = NewBox("NameTag", root, Cream);
        tag.GetComponent<Image>().sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{Art}/bubble.png");
        tag.GetComponent<Image>().type = Image.Type.Sliced;
        tag.anchorMin = tag.anchorMax = new Vector2(0.5f, 1);
        tag.pivot = new Vector2(0.5f, 0);
        tag.anchoredPosition = new Vector2(0, 8);
        var layout = tag.gameObject.AddComponent<HorizontalLayoutGroup>();
        layout.padding = new RectOffset(8, 8, 3, 3);
        layout.childControlWidth = layout.childControlHeight = true;
        var fitter = tag.gameObject.AddComponent<ContentSizeFitter>();
        fitter.horizontalFit = fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        building.nameText = NewText("Text", tag, 12, TextAlignmentOptions.Center);
        building.nameText.color = Ink;
        building.nameTag = tag.gameObject;
        return root.gameObject;
    }

    // HUD(22픽셀) 아래를 채우는 640×338 지도. TODO(아트): 컨셉이 정해지면 길 대신 배경 그림을 넣는다.
    static GameObject BuildMap()
    {
        RectTransform root = NewBox("Map", null, Ground);
        Place(root, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(0, -22));
        root.gameObject.AddComponent<RectMask2D>(); // 화면 밖으로 나간 길을 자른다.
        RectTransform roads = NewRect("Roads", root); // 배경 그림을 넣을 때 이 묶음만 지운다.
        Place(roads, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        var crossing = new Vector2(300, 190);
        var fork = new Vector2(400, 80);
        AddRoad(roads, crossing, new Vector2(285, 360));
        AddRoad(roads, crossing, new Vector2(430, 360));
        AddRoad(roads, crossing, new Vector2(660, 235));
        AddRoad(roads, crossing, new Vector2(-20, 145));
        AddRoad(roads, crossing, fork);
        AddRoad(roads, fork, new Vector2(480, -20));
        AddRoad(roads, fork, new Vector2(150, -20));

        var map = root.gameObject.AddComponent<MapView>();
        map.buildingPrefab = AssetDatabase.LoadAssetAtPath<MapBuilding>($"{Folder}/MapBuilding.prefab");
        map.area = NewRect("Buildings", root);
        Place(map.area, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        map.places = new List<MapView.Place>
        {
            new MapView.Place { locationId = "home", position = new Vector2(140, 208) },
            new MapView.Place { locationId = "car", position = new Vector2(272, 62) },
            new MapView.Place { locationId = "office", position = new Vector2(520, 110) },
        };

        // 회색 배경에서도 위쪽 흰 글자(남은 시간)가 읽히게 어두운 판을 깐다.
        RectTransform plate = NewBox("TimerPlate", root, new Color(Panel.r, Panel.g, Panel.b, 0.85f));
        Place(plate, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-60, -22), new Vector2(60, 0));
        return root.gameObject;
    }

    static GameObject BuildFadeIn()
    {
        RectTransform root = NewBox("FadeIn", null, Color.black);
        Place(root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        var fade = root.gameObject.AddComponent<FadeIn>();
        fade.cover = root.GetComponent<Image>();
        fade.cover.raycastTarget = true;
        fade.cover.enabled = false;
        return root.gameObject;
    }

    // 두 점을 잇는 회색 길. 좌표는 지도 왼쪽 아래에서 잰 픽셀이다.
    static void AddRoad(Transform map, Vector2 from, Vector2 to)
    {
        RectTransform road = NewBox("Road", map, Road);
        road.anchorMin = road.anchorMax = Vector2.zero;
        road.sizeDelta = new Vector2((to - from).magnitude + 10, 26); // 길끼리 만나는 곳이 비지 않게 조금 늘린다.
        road.anchoredPosition = (from + to) / 2;
        road.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(to.y - from.y, to.x - from.x) * Mathf.Rad2Deg);
    }
}
