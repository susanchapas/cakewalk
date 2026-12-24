using UnityEngine;

public static class CakewalkColors
{
    public static readonly Color Mocha = Hex("#4A3028");
    public static readonly Color Cinnamon = Hex("#7A5446");
    public static readonly Color Cocoa = Hex("#634539");
    public static readonly Color Cream = Hex("#FFF8F1");
    public static readonly Color Frosting = Hex("#FFFFFF");
    public static readonly Color Parchment = Hex("#FFF1D6");
    public static readonly Color Latte = Hex("#F3E3D7");
    public static readonly Color Chocolate = Hex("#5C3B2E");
    public static readonly Color PureSun = Hex("#FFD84A");
    public static readonly Color PeonyBundle = Hex("#FF9AAA");
    public static readonly Color AirplaneView = Hex("#7FB2F0");
    public static readonly Color Limeade = Hex("#C9DB5A");
    public static readonly Color NeonLime = Hex("#A6F53C");
    public static readonly Color TomatoJam = Hex("#F0845C");
    public static readonly Color Cherry = Hex("#E8473F");
    public static readonly Color Brick = Hex("#B8322B");
    public static readonly Color Berry = Hex("#CF4F86");
    public static readonly Color BubbleGum = Hex("#FF8EC4");
    public static readonly Color AutumnLavender = Hex("#C3B6F2");
    public static readonly Color DeepIndigo = Hex("#2E1F6B");
    public static readonly Color MonetPonds = Hex("#B5BA62");
    public static readonly Color TropicalRain = Hex("#008471");
    public static readonly Color Scrim = Hex("#4A302873");

    public static Color Hex(string hex)
    {
        ColorUtility.TryParseHtmlString(hex, out Color color);
        return color;
    }
}
