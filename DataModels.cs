using Microsoft.Maui.Controls;

namespace OneRugbyNavi2;

public sealed class TeamCard
{
    public string LeagueOneTeamId { get; init; } = "";
    public string TeamName { get; init; } = "";
    public string DivisionCode { get; init; } = "";
    public string OfficialTeamPageUrl { get; init; } = "";
    public bool CanOpenOfficialPage => TeamClubPageLink.CanOpenOfficialPage(OfficialTeamPageUrl);
    public string LogoUrl { get; init; } = "";
    public string? LocalAssetPath { get; init; }
    public string? BundledLogoPath { get; init; }
    public bool ShowLogoBadge => LocalAssetPath is not null || BundledLogoPath is null;
    public ImageSource? LogoSource => AssetImageResolver.CreateImageSource(LocalAssetPath)
        ?? (BundledLogoPath is null ? null : ImageSource.FromFile(BundledLogoPath));
    public string BadgeText => Initials.FromText(TeamName);
    public string MetaText => DivisionCode;
    public string RegistrationSummary { get; init; } = "登録区分: 選手データ未確認";
}
