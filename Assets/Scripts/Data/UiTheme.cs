using TMPro;
using UnityEngine;

/// <summary>The factory computer look in one asset (Resources/UiTheme). Every UI screen reads its colours, fonts, sizes and frame from here.</summary>
[CreateAssetMenu(fileName = "UiTheme", menuName = "UI/Ui Theme")]
public class UiTheme : ScriptableObject
{
    const string Path = "UiTheme";
    static UiTheme instance;
    public static UiTheme Instance => instance != null ? instance : (instance = Resources.Load<UiTheme>(Path));

    [Header("Colours")]
    public Color textAmber = new Color32(0xFF, 0xB0, 0x00, 0xFF);
    [Tooltip("Dimmer amber for detail; at least 4.5:1 on the background (ledger K1)")]
    public Color detailAmber = new Color32(0xC4, 0x86, 0x00, 0xFF);
    public Color pressColor = new Color32(0xFF, 0xD8, 0x66, 0xFF);
    [Tooltip("Failures only (ledger K3)")]
    public Color alarmRed = new Color32(0xFF, 0x5A, 0x4A, 0xFF);
    public Color background = new Color32(0x12, 0x0C, 0x02, 0xFF);
    public Color frameColor = new Color32(0x5A, 0x5A, 0x52, 0xFF);

    [Header("Safety plates (issue #21)")]
    public Color plateYellow = new Color32(0xF2, 0xC2, 0x00, 0xFF);
    public Color plateInk = new Color32(0x11, 0x11, 0x11, 0xFF);
    public Color okGreen = new Color32(0x1F, 0x7A, 0x3A, 0xFF);
    public float plateTextSize = 26f;

    [Header("Fonts")]
    public TMP_FontAsset headingFont;
    public TMP_FontAsset bodyFont;
    public float headingSize = 40f;
    [Min(24f)] public float bodySize = 36f;
    public float closeButtonSize = 56f;

    [Header("Frame")]
    [Tooltip("9-sliced metal frame with screws; set the border on the sprite")]
    public Sprite frameSprite;

    [Tooltip("Round sprite for the window screws; filled by UiThemeBuilder (built-in sprites are editor-only, so it must be a serialized reference)")]
    public Sprite screwSprite;

    [Header("Scan lines")]
    [Range(0f, 0.3f)] public float scanLineAlpha = 0.08f;
    [Min(2)] public int scanLinePitch = 4;
    [Range(0f, 1f)] public float headingGlowAlpha = 0.5f;
    [Range(0f, 1f)] public float headingGlowSoftness = 0.6f;
}
