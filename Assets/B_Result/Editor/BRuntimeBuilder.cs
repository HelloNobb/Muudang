using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static BUiPrefabBuilder;

// 게임 내내 유지되는 BRuntime 프리팹(소리, 영적능력 연출, 시연 단축키)을 만든다. 다시 실행하면 덮어쓴다.
// 소리 파일은 Assets/B_Result/Audio에 넣으면 이름 그대로 등록된다. bgm_으로 시작하면 배경음악이다.
public static class BRuntimeBuilder
{
    const string Folder = "Assets/B_Result/Resources";
    const string AudioFolder = "Assets/B_Result/Audio";
    const string Fx = "Assets/B_Result/Art/Fx";

    // 기본 크기(1)와 다르게 틀 효과음. 프리팹 인스펙터에서 바꿀 수 있다.
    static readonly Dictionary<string, float> Volumes = new Dictionary<string, float>
    {
        { "blip", 0.3f }, { "whoosh", 0.5f }, { "click", 0.7f }, { "inspect", 0.6f }, { "card_pick", 0.8f },
    };

    // 씬별 배경음악. TODO(기획)
    static readonly (string scene, string clip)[] Music =
    {
        ("Title", "bgm_night"), ("Boot", "bgm_night"), ("Hub", "bgm_night"), ("Request", "bgm_night"),
        ("Explore", "bgm_search"), ("Result", "bgm_night"), ("Ending", "bgm_night"),
    };

    [MenuItem("Tools/Jam/B/소리·연출 프리팹 생성 (덮어쓰기)")]
    public static void Build()
    {
        if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/B_Result", "Resources");
        var root = new GameObject("BRuntime");
        AddAudio(root);
        AddToll(root);
        root.AddComponent<DemoKeys>();
        PrefabUtility.SaveAsPrefabAsset(root, $"{Folder}/BRuntime.prefab");
        Object.DestroyImmediate(root);
        Debug.Log($"BRuntime 프리팹을 {Folder}에 만들었다.");
    }

    static void AddAudio(GameObject root)
    {
        var audio = root.AddComponent<GameAudio>();
        foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", new[] { AudioFolder }))
        {
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(AssetDatabase.GUIDToAssetPath(guid));
            if (clip.name.StartsWith("bgm_")) continue;
            audio.sounds.Add(new GameAudio.Sound
            {
                name = clip.name, clip = clip, volume = Volumes.TryGetValue(clip.name, out float volume) ? volume : 1f
            });
        }
        foreach ((string scene, string clip) in Music)
            audio.music.Add(new GameAudio.SceneMusic { scene = scene, clip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{AudioFolder}/{clip}.wav") });
    }

    // 모든 화면 위에 그리는 캔버스. 클릭은 받지 않는다(GraphicRaycaster가 없다).
    static void AddToll(GameObject root)
    {
        var go = new GameObject("TollCanvas", typeof(Canvas), typeof(CanvasScaler));
        go.transform.SetParent(root.transform, false);
        var canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.pixelPerfect = true;
        canvas.sortingOrder = 50;
        var scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(640, 360);
        scaler.matchWidthOrHeight = 0.5f;

        var toll = root.AddComponent<SpiritToll>();
        toll.canvas = canvas;
        toll.vignette = new Image[3];
        for (int i = 0; i < toll.vignette.Length; i++)
        {
            RectTransform layer = NewBox($"Vignette{i}", go.transform, new Color(1, 1, 1, 0));
            var image = layer.GetComponent<Image>();
            image.sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{Fx}/toll_vignette_{i}.png");
            image.SetNativeSize();
            toll.vignette[i] = image;
        }

        RectTransform flash = NewBox("Flash", go.transform, new Color32(159, 217, 214, 0));
        Place(flash, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        toll.flash = flash.GetComponent<Image>();

        RectTransform ripple = NewRect("Ripple", go.transform);
        ripple.sizeDelta = new Vector2(160, 160);
        toll.ripple = ripple.gameObject.AddComponent<RawImage>();
        toll.ripple.texture = AssetDatabase.LoadAssetAtPath<Texture2D>($"{Fx}/toll_ripple_sheet.png");
        toll.ripple.raycastTarget = false;
        toll.ripple.enabled = false;

        toll.floatText = NewText("SpentText", go.transform, 12, TextAlignmentOptions.Center);
        toll.floatText.color = new Color32(159, 217, 214, 255);
        toll.floatText.rectTransform.anchorMin = toll.floatText.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        toll.floatText.rectTransform.sizeDelta = new Vector2(80, 16);

        RectTransform banner = NewBox("EmptyBanner", go.transform, Plum);
        var plate = banner.GetComponent<Image>();
        plate.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/B_Result/Art/bubble.png");
        plate.type = Image.Type.Sliced;
        Place(banner, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-150, -74), new Vector2(150, -50));
        TMP_Text line = NewText("Text", banner, 12, TextAlignmentOptions.Center);
        line.text = "영적능력이 다했다. 더는 기억을 읽을 수 없다."; // TODO(기획)
        line.color = Cream;
        toll.banner = banner.gameObject;
    }
}
