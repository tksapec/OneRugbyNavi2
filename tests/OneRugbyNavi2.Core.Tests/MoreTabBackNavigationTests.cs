using Xunit;

namespace OneRugbyNavi2.Core.Tests;

public sealed class MoreTabBackNavigationTests
{
    [Theory]
    [InlineData("AttendancePlanPage.cs")]
    [InlineData("RankingPage.cs")]
    [InlineData("InfoPage.cs")]
    public void More_child_pages_use_the_shared_visible_back_header(string fileName)
    {
        var source = File.ReadAllText(Path.Combine(FindRepositoryRoot(), fileName));

        Assert.Contains("NavigationBackTitle(", source, StringComparison.Ordinal);
    }

    [Fact]
    public void Shared_back_header_has_accessible_target_and_returns_one_shell_route()
    {
        var source = File.ReadAllText(Path.Combine(FindRepositoryRoot(), "PageStyles.cs"));
        var headerStart = source.IndexOf("public static View NavigationBackTitle(", StringComparison.Ordinal);
        Assert.True(headerStart >= 0, "The shared visible Back header must exist.");
        var headerEnd = source.IndexOf("public static async Task ShowNavigationMenuAsync(", headerStart, StringComparison.Ordinal);
        Assert.True(headerEnd > headerStart, "The Back header must be bounded before the menu navigation helper.");
        var header = source[headerStart..headerEnd];

        Assert.Contains("MinimumHeightRequest = 48", header, StringComparison.Ordinal);
        Assert.Contains("SemanticProperties.SetDescription", header, StringComparison.Ordinal);
        Assert.Contains("SemanticProperties.SetHint", header, StringComparison.Ordinal);
        Assert.Contains("GoToAsync(\"..\")", header, StringComparison.Ordinal);
    }

    private static string FindRepositoryRoot()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
            if (File.Exists(Path.Combine(directory.FullName, "OneRugbyNavi2.sln"))) return directory.FullName;

        throw new DirectoryNotFoundException("Could not locate the repository root from the test output directory.");
    }
}
