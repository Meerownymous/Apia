using Xunit;

namespace Apia.Test.Shared.Databases;

/// <summary>Server that an environment variable names.</summary>
/// <remarks>It throws SkipException if the variable is not set.</remarks>
public sealed class EnvironmentServer(string name, string variable) : IServer
{
    public string ConnectionString() =>
        ConnectionOrSkip(
            new EnvironmentVariables()
                .GetValueOrDefault(variable, "")
        );

    private string ConnectionOrSkip(string connectionString) =>
        connectionString.Length == 0
            ? throw new SkipException(
                $"{name} was not exercised: {variable} is not set, so no server was available to run against"
            )
            : connectionString;
}
