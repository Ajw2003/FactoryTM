using UnityEditor;

/// <summary>Safety-plate icons (issue #21): sprites, no compression, no mipmaps, bilinear, alpha as transparency.</summary>
public class UiIconImport : AssetPostprocessor
{
    public const string Folder = "Assets/Resources/UiIcons/";

    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith(Folder)) return;
        var t = (TextureImporter)assetImporter;
        t.textureType = TextureImporterType.Sprite; t.spriteImportMode = SpriteImportMode.Single;
        t.textureCompression = TextureImporterCompression.Uncompressed; t.mipmapEnabled = false;
        t.filterMode = UnityEngine.FilterMode.Bilinear; t.alphaIsTransparency = true;
        var st = new TextureImporterSettings(); t.ReadTextureSettings(st); st.spriteMeshType = UnityEngine.SpriteMeshType.FullRect; st.wrapMode = UnityEngine.TextureWrapMode.Repeat; t.SetTextureSettings(st); // full rect so the stripe tile can repeat
    }
}
