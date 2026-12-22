using System.Security.Cryptography;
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

    // SHA-256 (hex) of the UTF-8 bytes of secrets that must never be used again. Store hashes only.
    private static readonly string[] RevokedJwtSecretHashes =
    [
        // Published in this repository's Git history by commit 75c6b4f.
        "0274FBAA88CD91AD1780F595105D5AAF7901778ECB2920F0F2712087D3F91B92",
        // Placeholder text of earlier versions of .env.example.
        "EFA66D6A225D897B98F17EA41553B3C77690A94CD4941903E530B747A87A3D86"
    ];

    public static void Validate(IConfiguration configuration)
    {
        var problems = GetProblems(configuration, RevokedJwtSecretHashes);
        if (problems.Count == 0)
        {
            return;
        }

        throw new InvalidOperationException(
            "Invalid startup configuration: " + string.Join("; ", problems) +
            ". See docs/13-local-configuration.md.");
    }

    internal static IReadOnlyList<string> GetProblems(
        IConfiguration configuration,
        IReadOnlyCollection<string> revokedSecretHashes)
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
        else if (revokedSecretHashes.Contains(HashSecret(secret)))
        {
            problems.Add($"'{JwtSecretKey}' is a revoked secret; generate a new one");
        }

        return problems;
    }

    private static string HashSecret(string secret) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(secret)));
}
