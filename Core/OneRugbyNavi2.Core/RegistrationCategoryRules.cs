namespace OneRugbyNavi2;

public sealed record RegistrationCategoryFact(string Category, string VerificationStatus, DateOnly? ValidFrom, DateOnly? ValidTo);
public sealed record RegistrationCategoryRuleResult(string? Category, string Status, bool IsLegacy, IReadOnlyList<int> FactIndexes);

public static class RegistrationCategoryRules
{
    public static RegistrationCategoryRuleResult Resolve(IReadOnlyList<RegistrationCategoryFact> facts,
        IReadOnlyCollection<string>? allowedCategories, IReadOnlyCollection<string>? legacyCategories, DateOnly asOf)
    {
        var relevant = facts.Select((fact, index) => (Fact: fact, Index: index))
            .Where(entry => entry.Fact is not null && entry.Fact.Category is not null)
            .Where(entry => entry.Fact.ValidFrom is null || entry.Fact.ValidFrom <= asOf)
            .Where(entry => entry.Fact.ValidTo is null || entry.Fact.ValidTo >= asOf)
            .ToArray();
        if (relevant.Length == 0) return new RegistrationCategoryRuleResult(null, "missing", false, []);

        var isLegacy = relevant.Any(entry => legacyCategories?.Contains(entry.Fact.Category, StringComparer.Ordinal) == true);
        if (isLegacy) return new RegistrationCategoryRuleResult(null, "conflict", true, relevant.Select(entry => entry.Index).ToArray());
        if (relevant.Any(entry => allowedCategories is not null && !allowedCategories.Contains(entry.Fact.Category, StringComparer.Ordinal)))
            return new RegistrationCategoryRuleResult(null, "unknown", false, relevant.Select(entry => entry.Index).ToArray());
        var codes = relevant.Select(entry => entry.Fact.Category).Distinct(StringComparer.Ordinal).ToArray();
        if (codes.Length != 1) return new RegistrationCategoryRuleResult(null, "conflict", false, relevant.Select(entry => entry.Index).ToArray());
        if (relevant.Any(entry => entry.Fact.VerificationStatus == "conflict"))
            return new RegistrationCategoryRuleResult(null, "conflict", false, relevant.Select(entry => entry.Index).ToArray());
        var status = relevant.Any(entry => entry.Fact.VerificationStatus == "official") ? "official" :
            relevant.Any(entry => entry.Fact.VerificationStatus == "secondary") ? "secondary" :
            relevant.All(entry => entry.Fact.VerificationStatus == "unverified") ? "unverified" : "unknown";
        return new RegistrationCategoryRuleResult(codes[0], status, false, relevant.Select(entry => entry.Index).ToArray());
    }
}
