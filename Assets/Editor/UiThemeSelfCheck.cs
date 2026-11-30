using UnityEngine;
using UnityEditor;

/// <summary>Batch: -executeMethod UiThemeSelfCheck.Run. Prints "UITHEME PASS/FAIL role ratio" per role; exits 1 on any FAIL.</summary>
public static class UiThemeSelfCheck
{
    static float Lin(float c) => c <= 0.03928f ? c / 12.92f : Mathf.Pow((c + 0.055f) / 1.055f, 2.4f);
    static float Lum(Color c) => 0.2126f * Lin(c.r) + 0.7152f * Lin(c.g) + 0.0722f * Lin(c.b);
    public static float Ratio(Color a, Color b)
    {
        float x = Lum(a), y = Lum(b);
        return (Mathf.Max(x, y) + 0.05f) / (Mathf.Min(x, y) + 0.05f);
    }

    [MenuItem("Tools/UI/Theme contrast self-check")]
    public static void Run()
    {
        var t = AssetDatabase.LoadAssetAtPath<UiTheme>("Assets/Resources/UiTheme.asset");
        if (t == null) { Debug.LogError("UITHEME FAIL no asset at Assets/Resources/UiTheme.asset"); if (Application.isBatchMode) EditorApplication.Exit(1); return; }
        int fails = 0;
        void Check(string role, Color c)
        {
            float r = Ratio(c, t.background);
            bool ok = r >= 4.5f; if (!ok) fails++;
            Debug.Log($"UITHEME {(ok ? "PASS" : "FAIL")} {role} {r:0.00}:1 on background");
        }
        Check("textAmber", t.textAmber); Check("detailAmber", t.detailAmber);
        Check("pressColor", t.pressColor); Check("alarmRed", t.alarmRed);
        bool sz = t.bodySize >= 24f && t.closeButtonSize >= 56f && t.headingFont && t.bodyFont;
        if (!sz) fails++;
        Debug.Log($"UITHEME {(sz ? "PASS" : "FAIL")} sizes and assets (body {t.bodySize}, close {t.closeButtonSize}, both fonts set)");
        if (Application.isBatchMode) EditorApplication.Exit(fails == 0 ? 0 : 1);
    }
}
