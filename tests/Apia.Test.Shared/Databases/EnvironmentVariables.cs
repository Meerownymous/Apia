using System.Collections;
using System.Diagnostics.CodeAnalysis;
using Apia.Null;

namespace Apia.Test.Shared.Databases;

/// <summary>Environment variables of this process.</summary>
// Read again every time.
public sealed class EnvironmentVariables : IReadOnlyDictionary<string, string>
{
    public string this[string key] =>
        TryGetValue(key, out var text)
            ? text
            : throw new KeyNotFoundException($"The environment holds no variable {key}.");

    public IEnumerable<string> Keys => this.Select(variable => variable.Key);

    public IEnumerable<string> Values => this.Select(variable => variable.Value);

    public int Count =>
        Environment.GetEnvironmentVariables()
            .Count;

    public bool ContainsKey(string key) => TryGetValue(key, out _);

    public bool TryGetValue(string key, [MaybeNullWhen(false)] out string value) =>
        Found(
            Environment.GetEnvironmentVariable(key),
            out value
        );

    public IEnumerator<KeyValuePair<string, string>> GetEnumerator()
    {
        var variables = Environment.GetEnvironmentVariables()
            .GetEnumerator();
        while (variables.MoveNext())
            yield return new KeyValuePair<string, string>($"{variables.Key}", $"{variables.Value}");
    }

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    /// <summary>Whether the variable is set, with its text.</summary>
    private static bool Found(string? text, out string value)
    {
        // .NET gives null for an environment variable that is not set.
        value = new NullFallback<string>(text, () => string.Empty)
            .Value();
        return new NullFallback<string, bool>(text, _ => true, () => false)
            .Value();
    }
}
