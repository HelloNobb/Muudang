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
    }
}
