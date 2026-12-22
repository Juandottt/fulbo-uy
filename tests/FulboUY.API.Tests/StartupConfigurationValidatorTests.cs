using System.Security.Cryptography;
using System.Text;
using FluentAssertions;
using FulboUY.API.Configuration;
using Microsoft.Extensions.Configuration;

namespace FulboUY.API.Tests;

[TestClass]
public class StartupConfigurationValidatorTests
{
    // Fictional values used only by these tests.
    private const string UsableSecret = "unit-test-only-signing-key-0123456789";
    private const string RevokedSecret = "unit-test-only-revoked-key-0123456789";

    private static readonly string[] RevokedHashes =
        [Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(RevokedSecret)))];

    [TestMethod]
    public void GetProblems_UsableConfiguration_ReturnsNoProblems()
    {
        StartupConfigurationValidator.GetProblems(BuildConfiguration(UsableSecret), RevokedHashes)
            .Should().BeEmpty();
    }

    [TestMethod]
    public void GetProblems_RevokedSecret_ReportsItWithoutRevealingTheValue()
    {
        var problems = StartupConfigurationValidator.GetProblems(BuildConfiguration(RevokedSecret), RevokedHashes);

        problems.Should().ContainSingle()
            .Which.Should().Contain("Jwt:Secret").And.Contain("revoked").And.NotContain(RevokedSecret);
    }

    [TestMethod]
    [DataRow(null)]
    [DataRow("")]
    [DataRow("   ")]
    public void Validate_MissingSecret_Throws(string? secret)
    {
        var act = () => StartupConfigurationValidator.Validate(BuildConfiguration(secret));

        act.Should().Throw<InvalidOperationException>().WithMessage("*'Jwt:Secret' is missing or empty*");
    }

    [TestMethod]
    public void Validate_SecretOf31Bytes_Throws()
    {
        var act = () => StartupConfigurationValidator.Validate(BuildConfiguration(new string('a', 31)));

        act.Should().Throw<InvalidOperationException>().WithMessage("*'Jwt:Secret' is shorter than*");
    }

    [TestMethod]
    public void Validate_PlaceholderPublishedInEnvExample_Throws()
    {
        // Public sample text from earlier versions of .env.example, long enough to pass the length check.
        const string placeholder = "cambia-esto-por-una-clave-segura-minimo-32-chars";

        var act = () => StartupConfigurationValidator.Validate(BuildConfiguration(placeholder));

        act.Should().Throw<InvalidOperationException>().WithMessage("*'Jwt:Secret' is a revoked secret*");
    }

    private static IConfiguration BuildConfiguration(string? jwtSecret) =>
        new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] = "Server=test;Database=test",
                ["Jwt:Secret"] = jwtSecret
            })
            .Build();
}
