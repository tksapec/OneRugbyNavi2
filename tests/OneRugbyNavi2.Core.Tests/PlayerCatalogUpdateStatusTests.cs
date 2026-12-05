using OneRugbyNavi2;
using Xunit;

namespace OneRugbyNavi2.Core.Tests;

public sealed class PlayerCatalogUpdateStatusTests
{
    [Fact]
    public void Unpublished_v2_with_current_v1_explains_that_existing_data_remains_visible()
    {
        var result = new PlayerCatalogUpdateResult(new PlayerCatalogDocument(), DateTimeOffset.UtcNow,
            Changed: false, UsedBundledManifest: false, HasNewerData: false);

        var message = PlayerCatalogUpdateStatus.SuccessMessage(result, v2Unavailable: true);

        Assert.Contains("まだ公開", message, StringComparison.Ordinal);
        Assert.Contains("現在のデータを表示", message, StringComparison.Ordinal);
    }

    [Fact]
    public void A_newer_legacy_catalog_is_reported_as_an_update_when_v2_is_unpublished()
    {
        var result = new PlayerCatalogUpdateResult(new PlayerCatalogDocument(), DateTimeOffset.UtcNow,
            Changed: true, UsedBundledManifest: false, HasNewerData: true);

        Assert.Contains("更新しました", PlayerCatalogUpdateStatus.SuccessMessage(result, v2Unavailable: true), StringComparison.Ordinal);
    }

    [Fact]
    public void Unchanged_published_catalog_is_reported_as_checked_not_failed()
    {
        var result = new PlayerCatalogUpdateResult(new PlayerCatalogDocument(), DateTimeOffset.UtcNow,
            Changed: false, UsedBundledManifest: false, HasNewerData: false);

        Assert.Contains("確認が完了", PlayerCatalogUpdateStatus.SuccessMessage(result, v2Unavailable: false), StringComparison.Ordinal);
    }

    [Fact]
    public void Older_remote_catalog_has_a_distinct_non_destructive_message()
    {
        var message = PlayerCatalogUpdateStatus.ErrorMessage(new PlayerCatalogNotNewerException(), v2Unavailable: true);

        Assert.Contains("未公開", message, StringComparison.Ordinal);
        Assert.Contains("より古いため適用しませんでした", message, StringComparison.Ordinal);
        Assert.Contains("現在のデータを表示", message, StringComparison.Ordinal);
    }
}
