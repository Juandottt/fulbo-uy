using System.Net;
using System.Net.Sockets;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.HttpOverrides;

namespace FulboUY.API.Configuration;

internal enum Attempt { Login, Register, Join }

/// <summary>Marks an endpoint that anyone can call without an account, so its calls are counted.</summary>
[AttributeUsage(AttributeTargets.Method)]
internal sealed class LimitAttemptsAttribute(Attempt attempt) : Attribute
{
    public Attempt Attempt { get; } = attempt;
}

/// <summary>
/// How many attempts are allowed. The first five count per address, and leave room for a whole
/// group on the same Wi-Fi or mobile network. The last two count everybody together, because each
/// password check uses processor time and the free plan stops the app when it runs out.
/// The counters are in memory: they start again when the app does.
/// </summary>
internal sealed class AttemptLimits
{
    public const string Section = "AttemptLimits";

    public int LoginsPer5Minutes { get; init; } = 40;
    public int LoginsPerDay { get; init; } = 200;
    public int RegistrationsPerHour { get; init; } = 40;
    public int JoinsPer5Minutes { get; init; } = 100;

    /// <summary>Every call to the API, of any kind. Opening a match makes about six.</summary>
    public int RequestsPerMinute { get; init; } = 600;

    public int PasswordsPer5Minutes { get; init; } = 300;
    public int PasswordsPerDay { get; init; } = 5000;
}

internal static class AttemptLimiting
{
    private static readonly TimeSpan FiveMinutes = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan Day = TimeSpan.FromDays(1);

    public static void AddAttemptLimits(this WebApplicationBuilder builder)
    {
        var limits = builder.Configuration.GetSection(AttemptLimits.Section).Get<AttemptLimits>() ?? new AttemptLimits();

        builder.Services.AddRateLimiter(options =>
        {
            // In this order, someone already blocked by address does not use up the total of the others.
            options.GlobalLimiter = PartitionedRateLimiter.CreateChained(
                PartitionedRateLimiter.Create<HttpContext, string>(context =>
                    context.Request.Path.StartsWithSegments("/api")
                        ? Window(GetAddress(context), limits.RequestsPerMinute, TimeSpan.FromMinutes(1))
                        : RateLimitPartition.GetNoLimiter("")),
                Limiter(GetAddress, attempt => attempt switch
                {
                    Attempt.Login => (limits.LoginsPer5Minutes, FiveMinutes),
                    Attempt.Register => (limits.RegistrationsPerHour, TimeSpan.FromHours(1)),
                    _ => (limits.JoinsPer5Minutes, FiveMinutes)
                }),
                Limiter(GetAddress, attempt => attempt == Attempt.Login ? (limits.LoginsPerDay, Day) : null),
                Limiter(_ => "passwords", attempt => attempt == Attempt.Join ? null : (limits.PasswordsPer5Minutes, FiveMinutes), shared: true),
                Limiter(_ => "passwords", attempt => attempt == Attempt.Join ? null : (limits.PasswordsPerDay, Day), shared: true));
            options.OnRejected = async (context, cancellationToken) =>
            {
                var wait = context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter) ? retryAfter : FiveMinutes;
                var response = context.HttpContext.Response;
                response.StatusCode = StatusCodes.Status429TooManyRequests;
                response.Headers.RetryAfter = ((int)Math.Ceiling(wait.TotalSeconds)).ToString();
                await response.WriteAsJsonAsync(
                    new { message = $"Hubo demasiados intentos. Probá de nuevo en {Describe(wait)}." }, cancellationToken);
            };
        });
    }

    /// <summary>
    /// Azure App Service receives the visitor and adds their address at the end of X-Forwarded-For.
    /// Only that last value is used: a visitor can write the ones before it. Elsewhere the header is ignored.
    /// </summary>
    public static void UseVisitorAddress(this WebApplication app)
    {
        var onAppService = !string.IsNullOrEmpty(app.Configuration["WEBSITE_SITE_NAME"]);
        // With this setting ASP.NET Core already reads the header, and reading it twice would trust a value of the visitor.
        var alreadyRead = string.Equals(app.Configuration["FORWARDEDHEADERS_ENABLED"], "true", StringComparison.OrdinalIgnoreCase);
        if (!onAppService || alreadyRead) return;

        var options = new ForwardedHeadersOptions
        {
            ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto,
            ForwardLimit = 1
        };
        // The proxy has no fixed address, and the app cannot be reached without going through it.
        options.KnownIPNetworks.Clear();
        options.KnownProxies.Clear();
        app.UseForwardedHeaders(options);
    }

    private static PartitionedRateLimiter<HttpContext> Limiter(
        Func<HttpContext, string> getKey, Func<Attempt, (int Permits, TimeSpan Window)?> getLimit, bool shared = false) =>
        PartitionedRateLimiter.Create<HttpContext, string>(context =>
        {
            var attempt = context.GetEndpoint()?.Metadata.GetMetadata<LimitAttemptsAttribute>()?.Attempt;
            if (attempt == null || getLimit(attempt.Value) is not var (permits, window))
                return RateLimitPartition.GetNoLimiter("");

            var key = shared ? getKey(context) : $"{attempt} {getKey(context)}";
            return Window(key, permits, window);
        });

    private static RateLimitPartition<string> Window(string key, int permits, TimeSpan window) =>
        RateLimitPartition.GetFixedWindowLimiter(
            key, _ => new FixedWindowRateLimiterOptions { PermitLimit = permits, Window = window });

    private static string GetAddress(HttpContext context)
    {
        var address = context.Connection.RemoteIpAddress;
        if (address == null) return "unknown";
        if (address.IsIPv4MappedToIPv6) address = address.MapToIPv4();
        // One home or phone has a whole /64 of IPv6 addresses
        return address.AddressFamily == AddressFamily.InterNetworkV6
            ? new IPAddress([.. address.GetAddressBytes().Take(8), .. new byte[8]]).ToString()
            : address.ToString();
    }

    private static string Describe(TimeSpan wait)
    {
        var minutes = (int)Math.Ceiling(wait.TotalMinutes);
        if (minutes <= 1) return "1 minuto";
        return minutes < 120 ? $"{minutes} minutos" : $"{(int)Math.Ceiling(wait.TotalHours)} horas";
    }
}
