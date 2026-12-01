using Xunit;

namespace OneRugbyNavi2.Core.Tests;

public sealed class PlayerRegistrationCategoryLogicTests
{
    [Theory]
    [InlineData("A-1", "official", "カテゴリA-1（公式確認）")]
    [InlineData("A-2", "secondary", "カテゴリA-2（二次資料）")]
    [InlineData("B", "unverified", "カテゴリB（未確認）")]
    public void ResolvesCategoryWithItsEvidenceStatus(string category, string status, string label)
    {
        var player = Player(new PlayerRegistrationCategory { Season = "2026-27", Category = category, VerificationStatus = status });
        var result = PlayerRegistrationCategoryLogic.Resolve(player, "2026-27");
        Assert.Equal(category, result.Category);
        Assert.Equal(label, result.DisplayLabel);
    }

    [Fact]
    public void DoesNotCarryPreviousSeasonCategoryForward()
    {
        var player = Player(new PlayerRegistrationCategory { Season = "2025-26", Category = "A", VerificationStatus = "official" });
        Assert.Equal("missing", PlayerRegistrationCategoryLogic.Resolve(player, "2026-27").VerificationStatus);
    }

    [Fact]
    public void DoesNotTreatLegacyCategoryAAsAConfirmedCurrentSeasonCategory()
    {
        var player = Player(new PlayerRegistrationCategory { Season = "2026-27", Category = "A", VerificationStatus = "unverified" });
        Assert.Equal("conflict", PlayerRegistrationCategoryLogic.Resolve(player, "2026-27").VerificationStatus);
    }

    [Fact]
    public void MarksSameSeasonOverlappingCategoriesAsConflict()
    {
        var player = Player(
            new PlayerRegistrationCategory { Season = "2026-27", Category = "B", VerificationStatus = "official" },
            new PlayerRegistrationCategory { Season = "2026-27", Category = "A-2", VerificationStatus = "secondary" });
        var result = PlayerRegistrationCategoryLogic.Resolve(player, "2026-27");
        Assert.Equal("conflict", result.VerificationStatus);
        Assert.Null(result.Category);
    }

    [Fact]
    public void UsesNonOverlappingCategoryChangeAtItsEffectiveDate()
    {
        var player = Player(
            new PlayerRegistrationCategory { Season = "2026-27", Category = "B", VerificationStatus = "official", ValidTo = new DateOnly(2026, 9, 30) },
            new PlayerRegistrationCategory { Season = "2026-27", Category = "A-2", VerificationStatus = "official", ValidFrom = new DateOnly(2026, 10, 1) });
        Assert.Equal("B", PlayerRegistrationCategoryLogic.Resolve(player, "2026-27", new DateOnly(2026, 9, 1)).Category);
        Assert.Equal("A-2", PlayerRegistrationCategoryLogic.Resolve(player, "2026-27", new DateOnly(2026, 10, 1)).Category);
    }

    [Fact]
    public void TeamCountsExcludeArchivedPlayersAndKeepUnknownSeparate()
    {
        var players = new[]
        {
            Player(new PlayerRegistrationCategory { Season = "2026-27", Category = "C", VerificationStatus = "official" }),
            Player(lifecycle: "departed"),
            Player(new PlayerRegistrationCategory { Season = "2026-27", Category = "B", VerificationStatus = "unverified" })
        };
        var counts = PlayerRegistrationCategoryLogic.Count(players, "2026-27");
        Assert.Equal(2, counts.ActivePlayers);
        Assert.Equal(1, counts.ByCategory["C"]);
        Assert.Equal(1, counts.Unverified);
    }

    private static PlayerRecord Player(params PlayerRegistrationCategory[] categories) => Player("active", categories);
    private static PlayerRecord Player(string lifecycle, params PlayerRegistrationCategory[] categories) => new()
    {
        PlayerId = Guid.NewGuid().ToString(), LifecycleStatus = lifecycle, RegistrationCategories = categories.ToList()
    };
}
