using System.Text.Json;
using System.Text.RegularExpressions;
using System.Globalization;

namespace OneRugbyNavi2;

public static partial class PlayerCatalogParser
{
    private const int SupportedSchemaVersion = 1;
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        PropertyNameCaseInsensitive = true
    };

    [GeneratedRegex(@"^(?<start>\d{4})-(?<end>\d{2})$", RegexOptions.CultureInvariant)]
    private static partial Regex SeasonRegex();

    public static bool TryParse(string? json, out PlayerCatalogDocument catalog, out IReadOnlyList<string> errors,
        bool allowSafeUnknownCategories = false)
    {
        catalog = null!;
        if (string.IsNullOrWhiteSpace(json))
        {
            errors = ["Catalog JSON is empty."];
            return false;
        }

        try
        {
            var parsed = JsonSerializer.Deserialize<PlayerCatalogDocument>(json, JsonOptions);
            if (parsed is null)
            {
                errors = ["Catalog JSON has no document."];
                return false;
            }

            if (!TryValidate(parsed, out errors, allowSafeUnknownCategories)) return false;
            catalog = parsed;
            return true;
        }
        catch (JsonException ex)
        {
            errors = [$"Invalid catalog JSON: {ex.Message}"];
            return false;
        }
    }

    /// <summary>Validates an already materialized catalog without serializing and parsing it again.</summary>
    public static bool TryValidate(PlayerCatalogDocument? parsed, out IReadOnlyList<string> errors,
        bool allowSafeUnknownCategories = false)
    {
        if (parsed is null)
        {
            errors = ["Catalog has no document."];
            return false;
        }

        var found = new List<string>();
        if (parsed.SchemaVersion != SupportedSchemaVersion) found.Add($"Unsupported schema version: {parsed.SchemaVersion}.");
        if (!IsValidSeason(parsed.Season)) found.Add("Season must use YYYY-YY format.");
        if (!string.IsNullOrEmpty(parsed.CatalogRevision) &&
            !DateOnly.TryParseExact(parsed.CatalogRevision, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out _))
            found.Add("Catalog revision must use YYYY-MM-DD format when present.");
        if (parsed.Players is null) found.Add("Players must be an array.");

        var ids = new HashSet<string>(StringComparer.Ordinal);
        if (parsed.Players is not null)
        {
            for (var i = 0; i < parsed.Players.Count; i++)
            {
                var player = parsed.Players[i];
                if (player is null) { found.Add($"Player at index {i} is null."); continue; }
                ValidatePlayer(player, ids, found, allowSafeUnknownCategories);
            }
        }

        errors = found;
        return found.Count == 0;
    }

    private static void ValidatePlayer(PlayerRecord player, HashSet<string> ids, List<string> errors, bool allowSafeUnknownCategories)
    {
        if (string.IsNullOrWhiteSpace(player.PlayerId)) errors.Add("Every player must have a stable playerId.");
        else if (!ids.Add(player.PlayerId.Trim())) errors.Add($"Duplicate playerId: {player.PlayerId}.");

        if (string.IsNullOrWhiteSpace(player.LifecycleStatus) ||
            !System.Text.RegularExpressions.Regex.IsMatch(player.LifecycleStatus, "^[a-z][a-z0-9-]{0,31}$"))
            errors.Add($"Player {player.PlayerId} has an invalid lifecycleStatus.");
        if (player.LifecycleStatus == "active" &&
            (string.IsNullOrWhiteSpace(player.CurrentTeamId) || string.IsNullOrWhiteSpace(player.CurrentTeamName)))
            errors.Add($"Player {player.PlayerId} must have a current team.");
        if (string.IsNullOrWhiteSpace(player.NameJa) && string.IsNullOrWhiteSpace(player.NameEn))
            errors.Add($"Player {player.PlayerId} must have a Japanese or English name.");
        if (player.HeightCm is <= 0 || player.WeightKg is <= 0) errors.Add($"Player {player.PlayerId} has an invalid height or weight.");

        ValidateStringList(player.Aliases, "aliases", player.PlayerId, errors);
        ValidateStringList(player.Positions, "positions", player.PlayerId, errors);
        ValidateStringList(player.Nationalities, "nationalities", player.PlayerId, errors);
        ValidateStringList(player.Schools, "schools", player.PlayerId, errors);

        if (player.RegistrationCategories is null)
        {
            errors.Add($"Player {player.PlayerId} has a null registrationCategories list.");
        }
        else
        {
            foreach (var category in player.RegistrationCategories)
            {
                if (category is null || !IsValidSeason(category.Season) || string.IsNullOrWhiteSpace(category.Category) ||
                    (category.Category is not ("A" or "A-1" or "A-2" or "B" or "C") &&
                     !(allowSafeUnknownCategories && System.Text.RegularExpressions.Regex.IsMatch(category.Category, "^[A-Z0-9-]{1,24}$"))))
                {
                    errors.Add($"Player {player.PlayerId} has an invalid registration category.");
                    continue;
                }

                if (category.VerificationStatus is not ("official" or "secondary" or "unverified" or "conflict"))
                    errors.Add($"Player {player.PlayerId} has an invalid registration category verification status.");
                if (category.ValidFrom is { } from && category.ValidTo is { } to && to < from)
                    errors.Add($"Player {player.PlayerId} has a reversed registration category effective period.");
                foreach (var source in category.Sources ?? [])
                {
                    if (source is null || string.IsNullOrWhiteSpace(source.Publisher) ||
                        !Uri.TryCreate(source.Url, UriKind.Absolute, out var categorySourceUri) || categorySourceUri.Scheme != Uri.UriSchemeHttps)
                        errors.Add($"Player {player.PlayerId} has an invalid registration category source.");
                }
            }
        }

        if (player.TeamHistory is null)
        {
            errors.Add($"Player {player.PlayerId} has a null teamHistory list.");
        }
        else
        {
            foreach (var history in player.TeamHistory)
            {
                if (history is null || string.IsNullOrWhiteSpace(history.TeamId) || string.IsNullOrWhiteSpace(history.TeamName))
                {
                    errors.Add($"Player {player.PlayerId} has an invalid teamHistory entry.");
                    continue;
                }

                if (history.Type is not ("club" or "university" or "highSchool"))
                    errors.Add($"Player {player.PlayerId} has an unsupported teamHistory type.");

                if (!IsValidOptionalSeason(history.FromSeason) || !IsValidOptionalSeason(history.ToSeason))
                    errors.Add($"Player {player.PlayerId} has an invalid teamHistory season.");
                if (IsValidSeason(history.FromSeason) && IsValidSeason(history.ToSeason) &&
                    SeasonStartYear(history.FromSeason) > SeasonStartYear(history.ToSeason))
                    errors.Add($"Player {player.PlayerId} has a reversed teamHistory range.");
            }
        }

        if (player.RepresentativeHistory is null)
        {
            errors.Add($"Player {player.PlayerId} has a null representativeHistory list.");
        }
        else
        {
            foreach (var history in player.RepresentativeHistory)
            {
                if (history is null || string.IsNullOrWhiteSpace(history.TeamName))
                {
                    errors.Add($"Player {player.PlayerId} has an invalid representativeHistory entry.");
                    continue;
                }

                ValidateStringList(history.Seasons, "representativeHistory.seasons", player.PlayerId, errors);
            }
        }

        if (player.Sources is null || player.Sources.Count == 0)
            errors.Add($"Player {player.PlayerId} must have at least one source.");
        else foreach (var source in player.Sources)
        {
            if (source is null || string.IsNullOrWhiteSpace(source.Publisher) ||
                !Uri.TryCreate(source.Url, UriKind.Absolute, out var uri) || uri.Scheme is not ("http" or "https"))
            {
                errors.Add($"Player {player.PlayerId} has an invalid source.");
                continue;
            }

            ValidateStringList(source.Fields, "source.fields", player.PlayerId, errors);
        }

        if (player.Portrait is not null)
        {
            if (!IsSafePortraitPath(player.Portrait.AssetPath)) errors.Add($"Player {player.PlayerId} has an unsafe portrait path.");
            if (player.Portrait.CropX < 0 || player.Portrait.CropY < 0 || player.Portrait.CropWidth <= 0 ||
                player.Portrait.CropHeight <= 0 || player.Portrait.CropX + player.Portrait.CropWidth > 1.000001 ||
                player.Portrait.CropY + player.Portrait.CropHeight > 1.000001)
                errors.Add($"Player {player.PlayerId} has invalid portrait crop coordinates.");
        }

        if (player.BirthDate is { } birthDate && birthDate > DateOnly.FromDateTime(DateTime.UtcNow))
            errors.Add($"Player {player.PlayerId} has a future birth date.");
    }

    private static bool IsSafePortraitPath(string? path)
    {
        if (string.IsNullOrWhiteSpace(path) || Path.IsPathRooted(path)) return false;
        var normalized = path.Replace('\\', '/');
        return normalized.StartsWith("player-portraits/", StringComparison.Ordinal) &&
               normalized.Split('/').All(part => part.Length > 0 && part is not ("." or "..")) &&
               !normalized.Contains(':');
    }

    private static void ValidateStringList(List<string>? values, string fieldName, string playerId, List<string> errors)
    {
        if (values is null)
        {
            errors.Add($"Player {playerId} has a null {fieldName} list.");
            return;
        }

        if (values.Any(string.IsNullOrWhiteSpace))
            errors.Add($"Player {playerId} has an empty or null value in {fieldName}.");
    }

    private static bool IsValidOptionalSeason(string? season)
        => string.IsNullOrWhiteSpace(season) || IsValidSeason(season);

    private static bool IsValidSeason(string? season)
    {
        if (string.IsNullOrWhiteSpace(season)) return false;
        var match = SeasonRegex().Match(season);
        if (!match.Success || !int.TryParse(match.Groups["start"].Value, out var startYear) ||
            !int.TryParse(match.Groups["end"].Value, out var endYear)) return false;
        return endYear == (startYear + 1) % 100;
    }

    private static int SeasonStartYear(string season)
        => int.TryParse(season.AsSpan(0, 4), out var year) ? year : 0;
}
