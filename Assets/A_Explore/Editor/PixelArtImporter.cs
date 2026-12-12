using UnityEditor;
using UnityEngine;

// A_Explore/Art 아래 그림을 아트 규칙(Sprite, Point 필터, 무압축, PPU 100, 밉맵 없음)으로 가져온다.
public class PixelArtImporter : AssetPostprocessor
{
    // 그림을 가져오기 전에 임포트 설정을 강제한다.
    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith("Assets/A_Explore/Art/")) return;
        var importer = (TextureImporter)assetImporter;
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.filterMode = FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.spritePixelsPerUnit = 100;
        importer.mipmapEnabled = false;
    }
}
