using Microsoft.Data.Sqlite;
using Xunit;

namespace OneRugbyNavi2.Core.Tests;

public sealed class SqliteProviderCompatibilityTests
{
    [Fact]
    public void CandidateProviderOpensSeedDatabaseAndSupportsTransactions()
    {
        SQLitePCL.Batteries.Init();
        var seedPath = Path.Combine(AppContext.BaseDirectory, "Fixtures", "leagueone_seed.db");
        Assert.True(File.Exists(seedPath), $"Seed database fixture not found: {seedPath}");
        using var connection = new SqliteConnection($"Data Source={seedPath};Mode=ReadOnly;Pooling=False");
        connection.Open();

        using (var version = connection.CreateCommand())
        {
            version.CommandText = "SELECT sqlite_version()";
            Assert.Equal("3.53.4", version.ExecuteScalar()?.ToString());
        }
        using (var teams = connection.CreateCommand())
        {
            teams.CommandText = "SELECT COUNT(*) FROM teams";
            Assert.Equal(26L, (long)teams.ExecuteScalar()!);
        }
        using var transaction = connection.BeginTransaction();
        using (var temp = connection.CreateCommand())
        {
            temp.Transaction = transaction;
            temp.CommandText = "CREATE TEMP TABLE candidate_probe(value INTEGER); INSERT INTO candidate_probe VALUES (7); SELECT value FROM candidate_probe";
            Assert.Equal(7L, (long)temp.ExecuteScalar()!);
        }
        transaction.Rollback();
    }
}
