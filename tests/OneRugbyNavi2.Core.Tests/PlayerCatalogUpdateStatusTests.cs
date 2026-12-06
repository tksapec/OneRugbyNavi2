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

    [Fact]
    public void Missing_v2_manifest_is_not_reported_as_a_transport_failure()
    {
        var exception = new PlayerCatalogDistributionUnavailableException("manifest not found", new HttpRequestException());

        var message = PlayerCatalogUpdateStatus.ErrorMessage(exception, v2Unavailable: true);

        Assert.Contains("分割版データ", message, StringComparison.Ordinal);
        Assert.Contains("配信先", message, StringComparison.Ordinal);
        Assert.Contains("現在の表示", message, StringComparison.Ordinal);
        Assert.DoesNotContain("通信を確認", message, StringComparison.Ordinal);
    }

    [Fact]
    public void V2_revision_rollback_is_not_reported_as_invalid_data()
    {
        var message = PlayerCatalogUpdateStatus.ErrorMessage(
            new PlayerCatalogRevisionRollbackException("revision is older"));

        Assert.Contains("保存済み", message, StringComparison.Ordinal);
        Assert.Contains("古い", message, StringComparison.Ordinal);
        Assert.DoesNotContain("検証できません", message, StringComparison.Ordinal);
    }
}
