using UnityEngine;

/// <summary>Phones default to 30 fps; ask for <see cref="MobileTargetFps"/>. PC keeps its quality-level vSync.</summary>
public static class FrameRate
{
    public const int MobileTargetFps = 60;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Apply()
    {
        if (!Application.isMobilePlatform) return;
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = MobileTargetFps;
    }
}
