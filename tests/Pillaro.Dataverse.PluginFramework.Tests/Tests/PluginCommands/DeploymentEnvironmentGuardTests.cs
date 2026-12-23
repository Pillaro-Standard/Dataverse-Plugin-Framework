using System.Reflection;
using System.Text.Json;
using Pillaro.Dataverse.PluginFramework.Cli.PluginCommands;

namespace Pillaro.Dataverse.PluginFramework.Tests.Tests.PluginCommands;

public class DeploymentEnvironmentGuardTests
{
    private const string Dev = "https://contoso-dev.crm4.dynamics.com/";
    private const string DevConnection = "AuthType=ClientSecret;Url=https://contoso-dev.crm4.dynamics.com;ClientId=x;ClientSecret=not-a-secret";
    private const string ProductionConnection = "AuthType=ClientSecret;Url=https://contoso.crm4.dynamics.com;ClientId=x;ClientSecret=not-a-secret";

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void CheckConfiguration_WithoutExpectedUrl_FailsOnlyWhenItIsRequired(string? expectedUrl)
    {
        Assert.Empty(DeploymentEnvironmentGuard.CheckConfiguration("debug", expectedUrl, false, ProductionConnection));

        var error = Assert.Single(DeploymentEnvironmentGuard.CheckConfiguration("debug", expectedUrl, true, DevConnection));
        Assert.Contains("profiles.debug.expectedEnvironmentUrl", error);
    }

    [Theory]
    [InlineData("Url=https://contoso-dev.crm4.dynamics.com")]
    [InlineData("url = https://CONTOSO-DEV.crm4.dynamics.com/ ; AuthType=OAuth")]
    [InlineData("AuthType=OAuth;ServiceUri=https://contoso-dev.crm4.dynamics.com/XRMServices")]
    [InlineData("AuthType=OAuth;Service Uri=https://contoso-dev.crm4.dynamics.com")]
    [InlineData("AuthType=OAuth;Server=https://contoso-dev.crm4.dynamics.com")]
    public void CheckConfiguration_WithTheExpectedHost_Passes(string connectionString)
    {
        Assert.Empty(DeploymentEnvironmentGuard.CheckConfiguration("debug", Dev, true, connectionString));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void CheckConfiguration_WithAnotherHost_NamesBothHostsAndNoSecret(bool required)
    {
        var error = Assert.Single(DeploymentEnvironmentGuard.CheckConfiguration("debug", Dev, required, ProductionConnection));

        Assert.Contains("'contoso.crm4.dynamics.com'", error);
        Assert.Contains("'contoso-dev.crm4.dynamics.com'", error);
        Assert.DoesNotContain("not-a-secret", error);
    }

    [Theory]
    [InlineData("contoso-dev.crm4.dynamics.com")]
    [InlineData("http://contoso-dev.crm4.dynamics.com")]
    [InlineData("dev")]
    public void CheckConfiguration_WithAnUnusableExpectedUrl_Fails(string expectedUrl)
    {
        var error = Assert.Single(DeploymentEnvironmentGuard.CheckConfiguration("debug", expectedUrl, false, DevConnection));

        Assert.Contains("not a valid https URL", error);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("AuthType=OAuth;Username=x")]
    [InlineData("not a connection string")]
    public void CheckConfiguration_WhenTheConnectionHasNoReadableUrl_LeavesTheDecisionToTheConnectedCheck(string? connectionString)
    {
        Assert.Empty(DeploymentEnvironmentGuard.CheckConfiguration("debug", Dev, true, connectionString));
    }

    [Fact]
    public void CheckConnected_ComparesTheEnvironmentTheClientReached()
    {
        DeploymentEnvironmentGuard.CheckConnected("debug", Dev, new Uri("https://Contoso-Dev.crm4.dynamics.com/XRMServices/2011/Organization.svc"));
        DeploymentEnvironmentGuard.CheckConnected("ci", string.Empty, new Uri("https://contoso.crm4.dynamics.com"));
        DeploymentEnvironmentGuard.CheckConnected("ci", null, null);

        var mismatch = Assert.Throws<InvalidOperationException>(() =>
            DeploymentEnvironmentGuard.CheckConnected("debug", Dev, new Uri("https://contoso.crm4.dynamics.com")));
        Assert.Contains("Nothing was deployed", mismatch.Message);
        Assert.Throws<InvalidOperationException>(() => DeploymentEnvironmentGuard.CheckConnected("debug", Dev, null));
    }

    [Theory]
    // The connection of another environment, with and without the flag
    [InlineData(Dev, false, 3)]
    [InlineData(Dev, true, 3)]
    // The flag without an expected environment
    [InlineData("", true, 3)]
    public async Task Deploy_ToAnUnexpectedEnvironment_StopsBeforeItConnects(string expectedUrl, bool required, int expectedExitCode)
    {
        var folder = Directory.CreateTempSubdirectory("pillaro-guard-");
        var variable = $"PILLARO_TEST_CONN_{Guid.NewGuid():N}";
        try
        {
            var settingsPath = Path.Combine(folder.FullName, "PillaroSettings.json");
            await File.WriteAllTextAsync(settingsPath, JsonSerializer.Serialize(new
            {
                solution = "Contoso",
                dataverse = new { connectionStringEnvironmentVariable = variable },
                defaultProfile = "debug",
                profiles = new { debug = new { pluginAssemblyPath = Assembly.GetExecutingAssembly().Location, expectedEnvironmentUrl = expectedUrl } }
            }), TestContext.Current.CancellationToken);
            Environment.SetEnvironmentVariable(variable, ProductionConnection);

            string[] arguments = ["deploy", "--settings", settingsPath, "--profile", "debug"];
            var exitCode = await PluginCommandRouter.RunAsync(required ? [.. arguments, "--require-expected-environment"] : arguments);

            Assert.Equal(expectedExitCode, exitCode);
            // Written only after the preflight, so its absence shows the command stopped there.
            Assert.False(Directory.Exists(Path.Combine(folder.FullName, "artifacts")));
        }
        finally
        {
            Environment.SetEnvironmentVariable(variable, null);
            folder.Delete(true);
        }
    }
}
