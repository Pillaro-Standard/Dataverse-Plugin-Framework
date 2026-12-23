using System.Data.Common;

namespace Pillaro.Dataverse.PluginFramework.Cli.PluginCommands;

/// <summary>
/// Keeps a deployment inside the environment its profile names (PF-ENV-006). The connection string comes
/// from an environment variable, so a wrong value must not be all that separates dev from production.
/// </summary>
internal static class DeploymentEnvironmentGuard
{
    // The names Microsoft.PowerPlatform.Dataverse.Client accepts for the environment URL.
    private static readonly string[] UrlKeys = ["Url", "ServiceUri", "Service Uri", "Server"];

    /// <summary>
    /// Checks the profile and the connection string before anything connects. Returns the errors; none
    /// means deployment may continue to <see cref="CheckConnected"/>.
    /// </summary>
    public static IReadOnlyCollection<string> CheckConfiguration(
        string profileName,
        string? expectedEnvironmentUrl,
        bool requireExpectedEnvironment,
        string? connectionString)
    {
        if (string.IsNullOrWhiteSpace(expectedEnvironmentUrl))
        {
            return requireExpectedEnvironment
                ? [$"Set profiles.{profileName}.expectedEnvironmentUrl in PillaroSettings.json to the environment this profile may deploy to (--require-expected-environment)."]
                : [];
        }

        if (!TryGetHost(expectedEnvironmentUrl, out var expectedHost))
        {
            return [$"profiles.{profileName}.expectedEnvironmentUrl in PillaroSettings.json is not a valid https URL: {expectedEnvironmentUrl}"];
        }

        // A URL that cannot be read here is not an error: CheckConnected decides on the real connection.
        return TryGetConnectionHost(connectionString, out var actualHost) && !SameHost(expectedHost, actualHost)
            ? [Mismatch(profileName, expectedHost, actualHost)]
            : [];
    }

    /// <summary>
    /// Checks the environment the client is really connected to. Call it before the first write.
    /// </summary>
    public static void CheckConnected(string profileName, string? expectedEnvironmentUrl, Uri? connectedUri)
    {
        if (string.IsNullOrWhiteSpace(expectedEnvironmentUrl))
        {
            return;
        }

        if (connectedUri == null)
        {
            throw new InvalidOperationException(
                $"The connected Dataverse environment could not be determined, so it cannot be checked against profiles.{profileName}.expectedEnvironmentUrl. Nothing was deployed.");
        }

        if (!TryGetHost(expectedEnvironmentUrl, out var expectedHost) || !SameHost(expectedHost, connectedUri.Host))
        {
            throw new InvalidOperationException(Mismatch(profileName, expectedHost, connectedUri.Host));
        }
    }

    private static string Mismatch(string profileName, string expectedHost, string actualHost)
    {
        return $"The connection points at '{actualHost}', but profile '{profileName}' may deploy only to '{expectedHost}' (expectedEnvironmentUrl). Nothing was deployed.";
    }

    private static bool SameHost(string expected, string actual)
    {
        return string.Equals(expected, actual, StringComparison.OrdinalIgnoreCase);
    }

    private static bool TryGetHost(string? url, out string host)
    {
        var valid = Uri.TryCreate(url?.Trim(), UriKind.Absolute, out var uri)
            && uri.Scheme == Uri.UriSchemeHttps
            && uri.Host.Length > 0;
        host = valid ? uri!.Host : string.Empty;
        return valid;
    }

    private static bool TryGetConnectionHost(string? connectionString, out string host)
    {
        host = string.Empty;
        try
        {
            var values = new DbConnectionStringBuilder { ConnectionString = connectionString };
            foreach (var key in UrlKeys)
            {
                if (values.TryGetValue(key, out var url))
                {
                    return TryGetHost(url as string, out host);
                }
            }
        }
        catch (ArgumentException)
        {
            // Malformed: the client reports it better than this check could.
        }

        return false;
    }
}
