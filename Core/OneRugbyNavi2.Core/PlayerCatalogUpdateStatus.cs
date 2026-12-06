namespace OneRugbyNavi2;

public sealed class PlayerCatalogNotNewerException : Exception
{
    public PlayerCatalogNotNewerException() : base("The published player catalog is older or less complete than the current catalog.") { }
}

public sealed class PlayerCatalogRevisionRollbackException(string message) : Exception(message);

public sealed class PlayerCatalogDistributionUnavailableException(string message, Exception innerException)
    : HttpRequestException(message, innerException, System.Net.HttpStatusCode.NotFound);

public static class PlayerCatalogUpdateStatus
{
    public static string SuccessMessage(PlayerCatalogUpdateResult result, bool v2Unavailable)
    {
        ArgumentNullException.ThrowIfNull(result);
        if (result.HasNewerData) return "新しい選手データに更新しました。";
        if (v2Unavailable) return "新しい分割版データはまだ公開されていません。従来版を確認し、現在のデータを表示しています。";
        if (result.UsedBundledManifest) return "同梱の一覧を使って確認しました。現在のデータを表示しています。";
        return "選手データの確認が完了しました。現在利用可能なデータを表示しています。";
    }

    public static string ErrorMessage(Exception exception, bool v2Unavailable = false)
    {
        ArgumentNullException.ThrowIfNull(exception);
        return exception switch
        {
            PlayerCatalogDistributionUnavailableException => "導入済みの分割版データを更新できません。配信先が見つからないため、現在の表示を維持しています。",
            PlayerCatalogRevisionRollbackException => "公開中の分割版データが保存済み世代より古いため適用しませんでした。保存済みの選手データを維持しています。",
            PlayerCatalogNotNewerException when v2Unavailable => "新しい分割版データは未公開で、従来版は現在の選手データより古いため適用しませんでした。現在のデータを表示しています。",
            PlayerCatalogNotNewerException => "公開データは現在の選手データより古いため適用しませんでした。現在の選手データを表示しています。",
            InvalidDataException => "GitHubの選手データを検証できませんでした。現在の選手データを表示しています。",
            HttpRequestException or TaskCanceledException => "通信を確認して、もう一度お試しください。現在の選手データを表示しています。",
            _ => "時間をおいて、もう一度お試しください。現在の選手データを表示しています。"
        };
    }
}
