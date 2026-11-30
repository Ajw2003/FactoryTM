using TMPro;
using UnityEditor;
using UnityEngine;

/// <summary>One-off: -executeMethod UiThemeBuilder.Build. Makes Resources/UiTheme.asset and points it at the existing TMP font assets. The frame sprite is left empty until the art pipeline approves one.</summary>
public static class UiThemeBuilder
{
    public static void Build()
    {
        var path = "Assets/Resources/UiTheme.asset";
        var theme = AssetDatabase.LoadAssetAtPath<UiTheme>(path);
        if (theme == null) { theme = ScriptableObject.CreateInstance<UiTheme>(); AssetDatabase.CreateAsset(theme, path); }
        theme.headingFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Thaleah_PixelFont/Materials/ThaleahFat_TTF SDF.asset");
        theme.bodyFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Art/monogram SDF.asset");
        theme.screwSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
        theme.plateYellow = new Color32(0xF2, 0xC2, 0x00, 0xFF); theme.plateInk = new Color32(0x11, 0x11, 0x11, 0xFF); theme.okGreen = new Color32(0x1F, 0x7A, 0x3A, 0xFF); theme.plateTextSize = 26f;
        EditorUtility.SetDirty(theme);
        AssetDatabase.SaveAssets();
        Debug.Log($"UITHEME built heading={theme.headingFont} body={theme.bodyFont}");
        if (Application.isBatchMode) EditorApplication.Exit(theme.headingFont && theme.bodyFont ? 0 : 1);
    }
}
