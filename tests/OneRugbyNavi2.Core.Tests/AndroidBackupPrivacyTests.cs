using System.Xml.Linq;
using Xunit;

namespace OneRugbyNavi2.Core.Tests;

public sealed class AndroidBackupPrivacyTests
{
    private static readonly string[] AttendanceDatabaseFiles =
    [
        "schedule-user-v1.db",
        "schedule-user-v1.db-wal",
        "schedule-user-v1.db-shm",
        "schedule-user-v1.db-journal"
    ];

    [Fact]
    public void LegacyAndAndroid12BackupRulesExcludeAttendanceDatabaseAndSidecarsFromFilesDomain()
    {
        var root = FindRepositoryRoot();
        var legacyRules = XDocument.Load(Path.Combine(root, "Platforms/Android/Resources/xml/backup_rules.xml"));
        var extractionRules = XDocument.Load(Path.Combine(root, "Platforms/Android/Resources/xml/data_extraction_rules.xml"));
        var ns = XNamespace.None;

        AssertExcluded(legacyRules.Root!.Elements(ns + "exclude"), ns);
        foreach (var backupMode in extractionRules.Root!.Elements())
            AssertExcluded(backupMode.Elements(ns + "exclude"), ns);
    }

    private static void AssertExcluded(IEnumerable<XElement> excludes, XNamespace ns)
    {
        var filesDomain = excludes
            .Where(element => (string?)element.Attribute("domain") == "file")
            .Select(element => (string?)element.Attribute("path"))
            .ToHashSet(StringComparer.Ordinal);

        foreach (var file in AttendanceDatabaseFiles)
            Assert.Contains(file, filesDomain);
    }

    private static string FindRepositoryRoot()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
            if (File.Exists(Path.Combine(directory.FullName, "OneRugbyNavi2.sln"))) return directory.FullName;

        throw new DirectoryNotFoundException("Could not locate the repository root from the test output directory.");
    }
}
