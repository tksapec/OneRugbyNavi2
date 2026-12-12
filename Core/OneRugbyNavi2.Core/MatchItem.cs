using System.Linq;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text.Json.Serialization;

namespace OneRugbyNavi2
{
    public class MatchItem : INotifyPropertyChanged
    {
        private bool _areScoresHidden;
        private bool _scoreVisibilityOverrideEnabled = true;

        public event PropertyChangedEventHandler? PropertyChanged;

        public bool AreScoresHidden
        {
            get => _areScoresHidden;
            set
            {
                SetScoresHidden(value);
            }
        }
        public string SeasonKey { get; set; } = "";
        public string SeasonLabel { get; set; } = "";
        public int SeasonStartYear { get; set; }
        public string CategoryCode { get; set; } = "";
        public string CategoryLabel { get; set; } = "";
        public string Division { get; set; } = "";
        public string Section { get; set; } = "";
        public string MatchDate { get; set; } = "";
        public string KickoffTime { get; set; } = "";
        public string Conference { get; set; } = "";
        public string HomeTeam { get; set; } = "";
        public string AwayTeam { get; set; } = "";
        public string Prefecture { get; set; } = "";
        public string Venue { get; set; } = "";
        public string VenueDisplayName { get; set; } = "";
        public int? HomeScore { get; set; }
        public int? AwayScore { get; set; }
        public string MatchStatus { get; set; } = "";
        public string MatchId { get; set; } = "";
        public string MatchCode { get; set; } = "";
        public string MatchInfoUrl { get; set; } = "";
        public string PreviewUrl { get; set; } = "";
        public string ReportUrl { get; set; } = "";
        public string BroadcastText { get; set; } = "";
        public string SourceUrl { get; set; } = "";
        public string? HomeLogoPath { get; set; }
        public string? AwayLogoPath { get; set; }
        public string HomeBadgeText { get; set; } = "";
        public string AwayBadgeText { get; set; } = "";

        public bool HasResult => !IsInProgress && !ScheduleSemantics.IsCancelledOrPostponed(MatchStatus) &&
                                 HomeScore.HasValue && AwayScore.HasValue;
        public bool CanToggleScoreVisibility => HasResult && _scoreVisibilityOverrideEnabled;
        public void SetScoreVisibilityPreference(bool hidden)
        {
            _scoreVisibilityOverrideEnabled = !hidden;
            SetScoresHidden(hidden);
            OnPropertyChanged(nameof(CanToggleScoreVisibility));
        }

        private void SetScoresHidden(bool hidden)
        {
            if (_areScoresHidden == hidden) return;
            _areScoresHidden = hidden;
            OnPropertyChanged(nameof(AreScoresHidden));
            OnPropertyChanged(nameof(HomeScoreText));
            OnPropertyChanged(nameof(AwayScoreText));
            OnPropertyChanged(nameof(ScoreText));
            OnPropertyChanged(nameof(ResultVisibilityActionText));
            OnPropertyChanged(nameof(ScoreVisibilityDescription));
        }
        public string HomeScoreText => HasResult ? (AreScoresHidden ? "••" : HomeScore!.Value.ToString(System.Globalization.CultureInfo.InvariantCulture)) : "-";
        public string AwayScoreText => HasResult ? (AreScoresHidden ? "••" : AwayScore!.Value.ToString(System.Globalization.CultureInfo.InvariantCulture)) : "-";
        public string ResultVisibilityActionText => AreScoresHidden ? "結果を表示" : "結果を隠す";
        public string ScoreVisibilityDescription => AreScoresHidden ? "試合結果は非表示です。結果を表示します" : "試合結果を表示中です。結果を隠します";
        public bool HasHomeLogo => !string.IsNullOrWhiteSpace(HomeLogoPath);
        public bool HasAwayLogo => !string.IsNullOrWhiteSpace(AwayLogoPath);
        public bool HasHomeBadge => !HasHomeLogo && !string.IsNullOrWhiteSpace(HomeBadgeText);
        public bool HasAwayBadge => !HasAwayLogo && !string.IsNullOrWhiteSpace(AwayBadgeText);
        public string ScoreText
        {
            get
            {
                if (HasResult)
                {
                    if (AreScoresHidden) return "•• - ••";
                    return $"{HomeScore} - {AwayScore}";
                }

                foreach (var status in StatusesShownWithoutScore)
                {
                    if (MatchStatus.Contains(status, System.StringComparison.Ordinal))
                    {
                        return MatchStatus;
                    }
                }

                return "vs";
            }
        }

        public string HomeVsAway => $"{HomeTeam} vs {AwayTeam}";
        public string DateTimeCompact => $"{MatchDate}  {KickoffTime}";
        [JsonIgnore]
        public string DateTimeDisplay => ScheduleSemantics.FormatMatchDateTime(SeasonStartYear, MatchDate, KickoffTime);
        public string RoundTimeCompact => string.IsNullOrWhiteSpace(KickoffTime) ? Section : $"{Section} · {KickoffTime}";
        public string VenueCompact => string.IsNullOrWhiteSpace(Prefecture) ? VenueDisplayName : $"{Prefecture}\u30FB{VenueDisplayName}";
        public bool IsInProgress => ScheduleSemantics.IsInProgress(MatchStatus);
        private bool IsCancelledOrPostponed => ScheduleSemantics.IsCancelledOrPostponed(MatchStatus);
        public bool IsCompleted => ScheduleSemantics.IsCompleted(MatchStatus, HomeScore, AwayScore);
        public bool HasStatusBadge => IsCompleted || HasSpecialStatus;
        public bool HasSpecialStatus => !IsCompleted && (IsInProgress || StatusesShownWithoutScore.Any(status => MatchStatus.Contains(status, System.StringComparison.Ordinal)));
        public string StatusBadgeText => IsCompleted ? "\u8A66\u5408\u7D42\u4E86" : MatchStatus;
        public string StatusText => StatusBadgeText is { Length: > 0 } badge ? badge : (HasResult ? "\u8A66\u5408\u7D42\u4E86" : "\u8A66\u5408\u524D");

        private static readonly string[] StatusesShownWithoutScore =
        {
            "\u4E2D\u6B62",
            "\u672A\u5B9A",
            "\u5EF6\u671F",
            "\u9806\u5EF6",
            "\u53D6\u6D88"
        };
        private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
