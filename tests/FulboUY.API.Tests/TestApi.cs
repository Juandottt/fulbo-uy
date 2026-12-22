using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using FulboUY.API.DTOs.Auth;
using FulboUY.Domain.Entities;
using FulboUY.Domain.Enums;
using FulboUY.Infrastructure.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace FulboUY.API.Tests;

/// <summary>
/// Runs the real API against a SQL Server database that belongs to this run only: it is created
/// with a unique name and dropped at the end, so no existing database is ever read or changed.
/// </summary>
[TestClass]
public static class TestApi
{
    internal const string ConnectionStringVariable = "API_TEST_CONNECTION_STRING";
    internal const string ClientPage = "<!doctype html><title>FulboUY test client</title>";
    private const string Password = "api-tests-only-password";

    private static WebApplicationFactory<Program>? _factory;
    private static DirectoryInfo? _webRoot;

    [AssemblyInitialize]
    public static async Task StartAsync(TestContext _)
    {
        var server = Environment.GetEnvironmentVariable(ConnectionStringVariable);
        if (string.IsNullOrWhiteSpace(server))
        {
            // A skipped suite must not look like a green one in CI.
            if (Environment.GetEnvironmentVariable("CI") != null)
                throw new InvalidOperationException($"{ConnectionStringVariable} is required in CI.");
            return;
        }

        var connectionString = new SqlConnectionStringBuilder(server)
        {
            // Any database named in the variable is ignored on purpose.
            InitialCatalog = $"FulboUY_ApiTests_{Guid.NewGuid():N}"
        }.ConnectionString;

        // Stands in for the built client.
        _webRoot = Directory.CreateTempSubdirectory("fulbouy-client-");
        await File.WriteAllTextAsync(Path.Combine(_webRoot.FullName, "index.html"), ClientPage);

        _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            // Not Development: user-secrets are not loaded.
            builder.UseEnvironment("ApiTests");
            builder.UseWebRoot(_webRoot.FullName);
            builder.UseSetting("ConnectionStrings:DefaultConnection", connectionString);
            builder.UseSetting("Jwt:Secret", Convert.ToBase64String(RandomNumberGenerator.GetBytes(48)));
        });

        await WithDatabaseAsync(database => database.Database.MigrateAsync());
    }

    [AssemblyCleanup]
    public static async Task StopAsync()
    {
        if (_factory == null) return;
        await WithDatabaseAsync(database => database.Database.EnsureDeletedAsync());
        await _factory.DisposeAsync();
        _webRoot!.Delete(recursive: true);
    }

    internal static void SkipWithoutDatabase()
    {
        if (_factory == null)
            Assert.Inconclusive($"Set {ConnectionStringVariable} to run the API tests (see docs/09_TEST_STRATEGY.md).");
    }

    internal static HttpClient CreateAnonymousClient() => _factory!.CreateClient();

    /// <summary>Registers a user with a player profile and returns a client signed in as that user.</summary>
    internal static async Task<TestUser> SignUpAsync(string name, UserRole role = UserRole.Player)
    {
        var client = CreateAnonymousClient();
        var credentials = new { email = $"{Guid.NewGuid():N}@example.com", password = Password };
        var registered = await ReadAsync<AuthResponse>(await client.PostAsJsonAsync("/api/auth/register", credentials));

        var profile = new PlayerProfile
        {
            UserId = registered.UserId, Name = name, Speed = 5, Defense = 5, Passing = 5, Shooting = 5
        };
        await WithDatabaseAsync(async database =>
        {
            database.PlayerProfiles.Add(profile);
            (await database.Users.SingleAsync(user => user.Id == registered.UserId)).Role = role;
            await database.SaveChangesAsync();
        });

        // The role travels in the token, so sign in after setting it.
        var session = await ReadAsync<AuthResponse>(await client.PostAsJsonAsync("/api/auth/login", credentials));
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", session.Token);
        return new TestUser(registered.UserId, profile.Id, client);
    }

    internal static Task WithDatabaseAsync(Func<AppDbContext, Task> action) =>
        WithServicesAsync(services => action(services.GetRequiredService<AppDbContext>()));

    internal static async Task WithServicesAsync(Func<IServiceProvider, Task> action)
    {
        await using var scope = _factory!.Services.CreateAsyncScope();
        await action(scope.ServiceProvider);
    }

    internal static async Task<T> ReadAsync<T>(HttpResponseMessage response)
    {
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<T>())!;
    }
}

internal sealed record TestUser(Guid UserId, Guid ProfileId, HttpClient Client);
