using UnityEditor;
using UnityEngine;

// B_Result/Art 그림을 CLAUDE.md의 픽셀아트 설정으로 맞춘다. 인스펙터에서 바꿔도 다시 임포트하면 이 값이 된다.
public class BArtImporter : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith("Assets/B_Result/Art/")) return;
        var importer = (TextureImporter)assetImporter;
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = 100;
        importer.filterMode = FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.mipmapEnabled = false;
        if (assetPath.EndsWith("/bubble.png")) importer.spriteBorder = Vector4.one * 6; // 말풍선·버튼용 9분할
        else if (assetPath.StartsWith("Assets/B_Result/Art/UI/"))
        {
            string file = System.IO.Path.GetFileNameWithoutExtension(assetPath);
            if (file == "fx_ghost_glow" || file == "fx_lantern_glow" || file == "fx_godray" || file == "fx_shadow")
                importer.filterMode = FilterMode.Bilinear;
            else if (file.StartsWith("btn_dark_")) importer.spriteBorder = new Vector4(6, 6, 6, 6);
            else if (file.StartsWith("btn_")) importer.spriteBorder = new Vector4(8, 8, 8, 8);
            else if (file == "hud_bar") importer.spriteBorder = new Vector4(8, 6, 8, 4);
            else if (file == "panel_frame" || file == "dialogue_box" || file == "card_slot")
                importer.spriteBorder = new Vector4(10, 10, 10, 10);
            else if (file == "card_frame") importer.spriteBorder = new Vector4(8, 8, 8, 8);
            else if (file.StartsWith("nameplate_") || file.StartsWith("plate_"))
                importer.spriteBorder = new Vector4(7, 7, 7, 7);
            else if (file == "marker_badge" || file == "window_frame")
                importer.spriteBorder = new Vector4(6, 6, 6, 6);
        }
    }
}
