using OneRugbyNavi2;
using System.Xml.Linq;
using Xunit;

namespace OneRugbyNavi2.Core.Tests;

public sealed class UiSemanticColorsTests
{
    [Theory]
    [MemberData(nameof(PalettePairs))]
    public void Semantic_text_pairs_meet_normal_text_contrast(string role, string theme, UiSemanticColorPair pair)
    {
        var ratio = UiSemanticColors.ContrastRatio(pair.Foreground, pair.Background);
        Assert.True(ratio >= 4.5, $"{theme} {role} contrast is {ratio:F2}:1.");
    }

    public static IEnumerable<object[]> PalettePairs()
    {
        foreach (var pair in UiSemanticColors.LightRoles) yield return [pair.Key, "light", pair.Value];
        foreach (var pair in UiSemanticColors.DarkRoles) yield return [pair.Key, "dark", pair.Value];
    }

    [Fact]
    public void Theme_palettes_cover_each_semantic_status_role()
    {
        Assert.Equal(UiSemanticColors.LightRoles.Keys.Order(), UiSemanticColors.DarkRoles.Keys.Order());
    }

    [Fact]
    public void Theme_helper_skips_unset_view_colors_safely()
    {
        var pageStyles = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "PageStyles.cs"));
        var helperStart = pageStyles.IndexOf("private static bool TryGetThemePair", StringComparison.Ordinal);
        Assert.True(helperStart >= 0);
        var helperEnd = pageStyles.IndexOf("public static T ThemeSemanticView", helperStart, StringComparison.Ordinal);
        Assert.True(helperEnd > helperStart);
        var helper = pageStyles[helperStart..helperEnd];

        Assert.Contains("Color? current", helper, StringComparison.Ordinal);
        var nullGuard = helper.IndexOf("if (current is null)", StringComparison.Ordinal);
        var nullReturn = helper.IndexOf("return false;", nullGuard, StringComparison.Ordinal);
        var colorComparison = helper.IndexOf("current.Equals(", StringComparison.Ordinal);
        Assert.True(nullGuard >= 0 && nullReturn > nullGuard && colorComparison > nullReturn,
            "Null colors must return before the helper calls Color.Equals.");
    }

    [Fact]
    public void Xaml_resources_and_android_primary_colors_match_the_semantic_palette()
    {
        XNamespace xaml = "http://schemas.microsoft.com/winfx/2009/xaml";
        var xamlColors = XDocument.Load(Path.Combine(AppContext.BaseDirectory, "Fixtures", "Colors.xaml"))
            .Root!.Elements()
            .Where(element => element.Name.LocalName == "Color")
            .ToDictionary(element => (string)element.Attribute(xaml + "Key")!, element => element.Value.Trim(), StringComparer.Ordinal);
        var expected = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["Primary"] = UiSemanticColors.Primary,
            ["PrimaryDark"] = UiSemanticColors.Navy,
            ["AppBackground"] = UiSemanticColors.Background,
            ["AppSurface"] = UiSemanticColors.Surface,
            ["AppText"] = UiSemanticColors.Text,
            ["AppNavy"] = UiSemanticColors.Navy,
            ["AppMuted"] = UiSemanticColors.Muted,
            ["AppStroke"] = UiSemanticColors.Stroke,
            ["AppChipBackground"] = UiSemanticColors.ChipBackground,
            ["AppSuccessBackground"] = UiSemanticColors.SuccessBackground,
            ["AppSuccessText"] = UiSemanticColors.SuccessText,
            ["AppWarningBackground"] = UiSemanticColors.WarningBackground,
            ["AppWarningText"] = UiSemanticColors.WarningText,
            ["AppErrorBackground"] = UiSemanticColors.ErrorBackground,
            ["AppErrorText"] = UiSemanticColors.ErrorText,
            ["AppBackgroundDark"] = UiSemanticColors.DarkBackground,
            ["AppSurfaceDark"] = UiSemanticColors.DarkSurface,
            ["AppTextDark"] = UiSemanticColors.DarkText,
            ["AppNavyDark"] = UiSemanticColors.DarkNavy,
            ["AppPrimaryDark"] = UiSemanticColors.DarkPrimary,
            ["AppMutedDark"] = UiSemanticColors.DarkMuted,
            ["AppStrokeDark"] = UiSemanticColors.DarkStroke,
            ["AppChipBackgroundDark"] = UiSemanticColors.DarkChipBackground,
            ["AppSuccessBackgroundDark"] = UiSemanticColors.DarkSuccessBackground,
            ["AppSuccessTextDark"] = UiSemanticColors.DarkSuccessText,
            ["AppWarningBackgroundDark"] = UiSemanticColors.DarkWarningBackground,
            ["AppWarningTextDark"] = UiSemanticColors.DarkWarningText,
            ["AppErrorBackgroundDark"] = UiSemanticColors.DarkErrorBackground,
            ["AppErrorTextDark"] = UiSemanticColors.DarkErrorText
        };
        foreach (var pair in expected)
            Assert.Equal(pair.Value, xamlColors[pair.Key], ignoreCase: true);

        var androidColors = XDocument.Load(Path.Combine(AppContext.BaseDirectory, "Fixtures", "AndroidColors.xml"))
            .Root!.Elements()
            .ToDictionary(element => (string)element.Attribute("name")!, element => element.Value.Trim(), StringComparer.Ordinal);
        Assert.Equal(UiSemanticColors.Primary, androidColors["colorPrimary"], ignoreCase: true);
        Assert.Equal(UiSemanticColors.Navy, androidColors["colorPrimaryDark"], ignoreCase: true);
    }
}
