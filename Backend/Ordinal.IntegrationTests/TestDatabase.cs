using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Npgsql;
using Ordinal.Api.Configuration;
using Ordinal.Api.Data;

namespace Ordinal.IntegrationTests;

internal static class TestDatabase
{
    private const string DefaultConnectionString =
        "Host=localhost;Port=5432;Database=ordinal_tests;Username=postgres;Password=1234";

    private static readonly string ConnectionString =
        Environment.GetEnvironmentVariable("ORDINAL_TEST_DB") ?? DefaultConnectionString;

    private static readonly SemaphoreSlim Gate = new(1, 1);
    private static bool _initialized;

    public static async Task<AppDbContext> CreateContextAsync()
    {
        await EnsureInitializedAsync();

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(ConnectionString)
            .Options;

        return new AppDbContext(options);
    }

    public static IOptions<JwtSettings> JwtOptions() => Options.Create(new JwtSettings
    {
        SecretKey = new string('x', 32),
        Issuer = "integration-tests",
        Audience = "integration-tests",
        ExpiryMinutes = 60
    });

    private static async Task EnsureInitializedAsync()
    {
        if (_initialized)
            return;

        await Gate.WaitAsync();

        try
        {
            if (_initialized)
                return;

            await CreateDatabaseIfMissingAsync();

            await using var context = new AppDbContext(
                new DbContextOptionsBuilder<AppDbContext>().UseNpgsql(ConnectionString).Options);

            await context.Database.MigrateAsync();

            _initialized = true;
        }
        finally
        {
            Gate.Release();
        }
    }

    private static async Task CreateDatabaseIfMissingAsync()
    {
        var builder = new NpgsqlConnectionStringBuilder(ConnectionString);
        var databaseName = builder.Database;

        builder.Database = "postgres";

        await using var connection = new NpgsqlConnection(builder.ConnectionString);
        await connection.OpenAsync();

        await using var command = new NpgsqlCommand($"CREATE DATABASE \"{databaseName}\"", connection);

        try
        {
            await command.ExecuteNonQueryAsync();
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.DuplicateDatabase)
        {
        }
    }
}
