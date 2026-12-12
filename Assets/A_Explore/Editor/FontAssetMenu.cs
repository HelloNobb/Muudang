using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

// _Shared/Fonts의 픽셀 폰트로 한글용 TMP 폰트 에셋을 만들고(래스터는 한글을 미리 구워 Static) 기본 폰트를 지정한다.
public static class FontAssetMenu
{
    const string FontFolder = "Assets/_Shared/Fonts";
    const string DefaultFontFile = "Galmuri11.ttf";

    // 폰트 파일, 샘플링 크기, 래스터 여부. 래스터는 설계 픽셀 크기와 같아야 픽셀이 안 뭉개진다.
    static readonly (string file, int pointSize, bool raster)[] Fonts =
    {
        ("Galmuri11.ttf", 12, true),
        ("Galmuri11-Condensed.ttf", 12, true),
        ("Galmuri7.ttf", 8, true),
        ("DungGeunMo.ttf", 16, true),
        ("DNFBitBitv2.ttf", 90, false), // 설계 크기를 몰라 SDF로 둔다
        ("PFStardust.ttf", 90, false),  // 설계 크기를 몰라 SDF로 둔다
    };

    const string CharsetPath = "Assets/A_Explore/Editor/KoreanCharset.txt"; // ASCII + 한글 자모 + 완성형 2350자 + 문장부호

    // 래스터 폰트 아틀라스에 자주 쓰는 한글을 미리 구워 Static으로 고정한다.
    // Dynamic 아틀라스는 글리프 표만 저장되고 텍스처가 1×1로 저장돼 다시 열면 글자가 깨졌다.
    [MenuItem("Tools/Jam/Bake Korean Pixel Fonts")]
    public static void BakeKoreanFonts()
    {
        string characters = File.ReadAllText(CharsetPath);
        foreach (var (file, _, raster) in Fonts)
        {
            if (!raster) continue;
            var fontAsset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>($"{FontFolder}/{Path.GetFileNameWithoutExtension(file)} TMP.asset");
            fontAsset.atlasPopulationMode = AtlasPopulationMode.Dynamic;
            fontAsset.isMultiAtlasTexturesEnabled = false;
            fontAsset.ClearFontAssetData(true);
            fontAsset.TryAddCharacters(characters, out string missing);
            fontAsset.atlasPopulationMode = AtlasPopulationMode.Static;
            fontAsset.atlasTexture.filterMode = FilterMode.Point;
            EditorUtility.SetDirty(fontAsset.atlasTexture);
            EditorUtility.SetDirty(fontAsset);
            Debug.Log($"{fontAsset.name}: 글리프 {fontAsset.characterTable.Count}개, 아틀라스 {fontAsset.atlasTexture.width}×{fontAsset.atlasTexture.height}, 빠진 글자 {missing?.Length ?? 0}개");
        }
        AssetDatabase.SaveAssets();
    }

    // 없는 폰트 에셋만 만든다. 이미 있으면 건드리지 않아 GUID 참조가 유지된다.
    [MenuItem("Tools/Jam/Create TMP Fonts")]
    static void CreateFonts()
    {
        if (TMP_Settings.instance == null)
        {
            Debug.LogError("TMP Settings가 없다. Window > TextMeshPro > Import TMP Essential Resources를 먼저 실행할 것.");
            return;
        }

        foreach (var (file, pointSize, raster) in Fonts)
        {
            string assetName = Path.GetFileNameWithoutExtension(file) + " TMP";
            string assetPath = $"{FontFolder}/{assetName}.asset";
            if (AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath) != null) continue;

            var font = AssetDatabase.LoadAssetAtPath<Font>($"{FontFolder}/{file}");
            if (font == null)
            {
                Debug.LogError($"폰트 파일 없음: {FontFolder}/{file}");
                continue;
            }

            var renderMode = raster ? GlyphRenderMode.RASTER_HINTED : GlyphRenderMode.SDFAA;
            var fontAsset = TMP_FontAsset.CreateFontAsset(font, pointSize, raster ? 1 : 9, renderMode, 1024, 1024);
            var atlas = fontAsset.atlasTextures[0];
            atlas.name = assetName + " Atlas";
            if (raster) atlas.filterMode = FilterMode.Point;
            fontAsset.material.name = atlas.name + " Material";

            AssetDatabase.CreateAsset(fontAsset, assetPath);
            AssetDatabase.AddObjectToAsset(atlas, fontAsset);
            AssetDatabase.AddObjectToAsset(fontAsset.material, fontAsset);
        }

        TMP_Settings.defaultFontAsset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(
            $"{FontFolder}/{Path.GetFileNameWithoutExtension(DefaultFontFile)} TMP.asset");
        EditorUtility.SetDirty(TMP_Settings.instance);
        AssetDatabase.SaveAssets();
        Debug.Log($"TMP 폰트 생성 완료. 기본 폰트: {TMP_Settings.defaultFontAsset?.name}");
    }
}
