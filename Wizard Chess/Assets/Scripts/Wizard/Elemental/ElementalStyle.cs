using UnityEngine;

/// <summary>
/// The look of each element in one place: colours and move timing. See docs/ArtDirection/README.md.
/// Hit is the moment a move lands. Each sound file has its impact at the same moment, so change both together.
/// </summary>
public static class ElementalStyle
{
    // Indexed by ChessConstants.ELEMENT_*: none, fire, earth, lightning, ice, shadow
    private static readonly Color[] UI = { new Color(.8f, .8f, .85f), C("FF8A3D"), C("8BE06A"), C("EAFF5A"), C("8FE6FF"), C("C08BFF") };
    private static readonly Color[] LightCol = { Color.white, C("FF7A2A"), C("E8FFC0"), C("F4FFB0"), C("6FC8FF"), C("9A3CFF") };
    private static readonly float[] HitTimes = { .4f, .42f, .62f, .20f, .55f, .63f };
    private static readonly float[] Durations = { .4f, .58f, .90f, .42f, .72f, 1.05f };
    private static readonly string[] SoundNames = { null, "fire", "earth", "lightning", "ice", "shadow" };

    public static readonly Color[] Flame = { C("FF4A0A"), C("FF6A12"), C("FF2F05") };
    public static readonly Color[] Leaf = { C("79C92C"), C("A9D934"), C("E08A22"), C("4F9A22") };
    public static readonly Color[] Dust = { C("A48A62"), C("8C7351"), C("BFA67C") };
    public static readonly Color[] Stone = { C("6D5B45"), C("8B7658") };
    public static readonly Color[] Violet = { C("B04BFF"), C("7A2CFF"), C("E08BFF") };
    public static readonly Color[] Mist = { Color.white, C("E3F6FF") };
    public static readonly Color[] Spark = { C("EAFF5A"), C("F3FF8A") };

    public static readonly Color WhiteArmy = C("FFC94D");
    public static readonly Color BlackArmy = C("A34DFF");

    public static Color UIColor(int element) { return UI[Safe(element)]; }
    public static Color LightColor(int element) { return LightCol[Safe(element)]; }
    public static float Hit(int element) { return HitTimes[Safe(element)]; }
    public static float Duration(int element) { return Durations[Safe(element)]; }
    public static string Sound(int element) { return SoundNames[Safe(element)]; }
    public static Color ArmyColor(int color) { return color == ChessConstants.WHITE ? WhiteArmy : BlackArmy; }

    private static int Safe(int e) { return e >= 0 && e < UI.Length ? e : 0; }
    private static Color C(string hex) { Color c; ColorUtility.TryParseHtmlString("#" + hex, out c); return c; }
}
