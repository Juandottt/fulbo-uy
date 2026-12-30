using System.Data.Common;
using System.Net;
using FluentAssertions;
using FulboUY.Infrastructure.Data;
using FulboUY.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;

namespace FulboUY.API.Tests;

/// <summary>What the API needs to run on a host: serve the built client and wait for a paused database.</summary>
[TestClass]
public class HostingTests
{
    [TestInitialize]
    public void Initialize() => TestApi.SkipWithoutDatabase();

    [TestMethod]
    [DataRow("/")]
    [DataRow("/join/3f1c2a9e-0000-0000-0000-000000000000")]
    [DataRow("/matches/new")]
    public async Task ClientPaths_ReturnTheClient(string path)
    {
        var response = await TestApi.CreateAnonymousClient().GetAsync(path);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await response.Content.ReadAsStringAsync()).Should().Be(TestApi.ClientPage);
        // An old page would ask for scripts that a new deploy no longer has.
        (response.Headers.CacheControl?.NoCache).Should().BeTrue();
    }

    [TestMethod]
    public async Task ClientScripts_AreCompressedAndKeptByTheBrowser()
    {
        var request = new HttpRequestMessage(HttpMethod.Get, "/assets/app-1a2b3c.js");
        request.Headers.Add("Accept-Encoding", "gzip, br");

        var response = await TestApi.CreateAnonymousClient().SendAsync(request);

        // The free plan stops the app after 165 MB in a day.
        response.Content.Headers.ContentEncoding.Should().ContainSingle();
        (await response.Content.ReadAsByteArrayAsync()).Length.Should().BeLessThan(TestApi.ClientScript.Length / 4);
        // The name changes with the content, so it never has to be asked for again.
        response.Headers.CacheControl!.MaxAge.Should().BeGreaterThan(TimeSpan.FromDays(300));
    }

    [TestMethod]
    [DataRow("/api/unknown")]
    [DataRow("/assets/missing.js")]
    public async Task UnknownApiPathsAndFiles_AreNotFound(string path)
    {
        var response = await TestApi.CreateAnonymousClient().GetAsync(path);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [TestMethod]
    public async Task LockedAction_WaitsForADatabaseThatIsWakingUp()
    {
        await TestApi.WithServicesAsync(async services =>
        {
            var failure = new FailsToConnectOnce();
            var options = new DbContextOptionsBuilder<AppDbContext>(
                services.GetRequiredService<DbContextOptions<AppDbContext>>()).AddInterceptors(failure).Options;
            await using var database = new AppDbContext(options);

            var result = await new MatchRepository(database).ExecuteLockedAsync(Guid.NewGuid(), () => Task.FromResult(7));

            result.Should().Be(7);
            failure.Attempts.Should().Be(2);
        });
    }

    /// <summary>EF Core treats a TimeoutException as transient, like the errors of a paused Azure SQL database.</summary>
    private sealed class FailsToConnectOnce : DbConnectionInterceptor
    {
        public int Attempts { get; private set; }

        public override ValueTask<InterceptionResult> ConnectionOpeningAsync(
            DbConnection connection, ConnectionEventData eventData, InterceptionResult result, CancellationToken cancellationToken = default) =>
            ++Attempts == 1 ? throw new TimeoutException("The database is not ready.") : ValueTask.FromResult(result);
    }
}
