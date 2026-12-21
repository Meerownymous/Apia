namespace Apia.Test.Shared.Databases;

/// <summary>A variable of the environment of the process, by its name.</summary>
public sealed class EnvironmentVariable(string name) : IVariable
{
    public string Text() =>
        Text(
            Environment.GetEnvironmentVariable(name)
        );

    /// <summary>The text of the variable, empty where it is not set.</summary>
    private static string Text(string? text) =>
        // Environment answers null for a variable that is not set.
#pragma warning disable STRICT1016
        text == null ? string.Empty : text;
#pragma warning restore STRICT1016
}
