using System.Text;
using Microsoft.Extensions.Configuration;

namespace FulboUY.API.Configuration;

/// <summary>
/// Fails fast at startup when required private configuration is missing or unusable.
/// Messages name configuration keys only; they never include configuration values.
/// </summary>
internal static class StartupConfigurationValidator
{
    internal const string ConnectionStringKey = "ConnectionStrings:DefaultConnection";
    internal const string JwtSecretKey = "Jwt:Secret";

    // Tokens are signed with HMAC-SHA256 (SecurityAlgorithms.HmacSha256 in AuthService), and the
    // key is the UTF-8 bytes of the secret. RFC 7518 section 3.2 requires an HS256 key of at least
    // 256 bits (32 bytes). If the signing algorithm changes, review this minimum.
    internal const int MinJwtSecretBytes = 32;

    public static void Validate(IConfiguration configuration)
    {
        var problems = GetProblems(configuration);
        if (problems.Count == 0)
        {
            return;
        }

        throw new InvalidOperationException(
            "Invalid startup configuration: " + string.Join("; ", problems) +
            ". See docs/13-local-configuration.md.");
    }

    internal static IReadOnlyList<string> GetProblems(IConfiguration configuration)
    {
        var problems = new List<string>();

        if (string.IsNullOrWhiteSpace(configuration.GetConnectionString("DefaultConnection")))
        {
            problems.Add($"'{ConnectionStringKey}' is missing or empty");
        }

        var secret = configuration[JwtSecretKey];
        if (string.IsNullOrWhiteSpace(secret))
        {
            problems.Add($"'{JwtSecretKey}' is missing or empty");
        }
        else if (Encoding.UTF8.GetByteCount(secret) < MinJwtSecretBytes)
        {
            problems.Add($"'{JwtSecretKey}' is shorter than the {MinJwtSecretBytes} bytes required for HS256");
        }

        return problems;
    }
}
