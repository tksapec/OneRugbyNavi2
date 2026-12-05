namespace OneRugbyNavi2;

public readonly record struct UiSemanticColorPair(string Background, string Foreground);

public static class UiSemanticColors
{
    public const string Primary = "#0057B8";
    public const string Navy = "#10233F";
    public const string Text = "#172033";
    public const string Muted = "#667085";
    public const string ChipBackground = "#EDF3FF";
    public const string Background = "#F5F7FB";
    public const string Surface = "#FFFFFF";
    public const string Stroke = "#E5EAF3";
    public const string InformationBackground = "#EAF3FF";
    public const string InformationStroke = "#BBD7FF";
    public const string WarningStroke = "#FFE3A3";
    public const string SuccessBackground = "#E8F5E2";
    public const string SuccessText = "#2E7D32";
    public const string WarningBackground = "#FFF8E6";
    public const string WarningText = "#7A4E00";
    public const string ErrorBackground = "#FDECEF";
    public const string ErrorText = "#9B1C2B";
    public const string DarkBackground = "#101B2B";
    public const string DarkSurface = "#192A40";
    public const string DarkText = "#F3F6FA";
    public const string DarkNavy = "#D8E7FB";
    public const string DarkPrimary = "#6EAFFF";
    public const string DarkMuted = "#B7C3D3";
    public const string DarkStroke = "#35465D";
    public const string DarkInformationBackground = "#1B3654";
    public const string DarkInformationStroke = "#42668F";
    public const string DarkWarningStroke = "#8B7137";
    public const string DarkChipBackground = "#233D5C";
    public const string DarkSuccessBackground = "#1E3C2B";
    public const string DarkSuccessText = "#8FD39E";
    public const string DarkWarningBackground = "#42351A";
    public const string DarkWarningText = "#FFD36B";
    public const string DarkErrorBackground = "#4A222A";
    public const string DarkErrorText = "#FF9AA8";

    public static IReadOnlyDictionary<string, UiSemanticColorPair> LightRoles { get; } = new Dictionary<string, UiSemanticColorPair>(StringComparer.Ordinal)
    {
        ["text"] = new(Surface, Text),
        ["muted"] = new(Surface, Muted),
        ["primary"] = new(Primary, Surface),
        ["chip"] = new(ChipBackground, Navy),
        ["success"] = new(SuccessBackground, SuccessText),
        ["warning"] = new(WarningBackground, WarningText),
        ["error"] = new(ErrorBackground, ErrorText)
    };

    public static IReadOnlyDictionary<string, UiSemanticColorPair> DarkRoles { get; } = new Dictionary<string, UiSemanticColorPair>(StringComparer.Ordinal)
    {
        ["text"] = new(DarkSurface, DarkText),
        ["muted"] = new(DarkSurface, DarkMuted),
        ["primary"] = new(Primary, Surface),
        ["chip"] = new(DarkChipBackground, DarkNavy),
        ["success"] = new(DarkSuccessBackground, DarkSuccessText),
        ["warning"] = new(DarkWarningBackground, DarkWarningText),
        ["error"] = new(DarkErrorBackground, DarkErrorText)
    };

    public static double ContrastRatio(string foreground, string background)
    {
        var first = RelativeLuminance(Parse(foreground));
        var second = RelativeLuminance(Parse(background));
        var lighter = Math.Max(first, second);
        var darker = Math.Min(first, second);
        return (lighter + 0.05) / (darker + 0.05);
    }

    private static (double Red, double Green, double Blue) Parse(string value)
    {
        var hex = value.TrimStart('#');
        if (hex.Length != 6 || !uint.TryParse(hex, System.Globalization.NumberStyles.HexNumber,
                System.Globalization.CultureInfo.InvariantCulture, out var rgb))
            throw new ArgumentException("Colors must use #RRGGBB notation.", nameof(value));
        return (((rgb >> 16) & 255) / 255d, ((rgb >> 8) & 255) / 255d, (rgb & 255) / 255d);
    }

    private static double RelativeLuminance((double Red, double Green, double Blue) color)
    {
        static double Linearize(double channel) => channel <= 0.04045 ? channel / 12.92 : Math.Pow((channel + 0.055) / 1.055, 2.4);
        return 0.2126 * Linearize(color.Red) + 0.7152 * Linearize(color.Green) + 0.0722 * Linearize(color.Blue);
    }
}
