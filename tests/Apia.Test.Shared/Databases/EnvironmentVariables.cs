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

    public bool TryGetValue(string key, [MaybeNullWhen(false)] out string value)
    {
        var texts = Texts(key);
        value = string.Concat(texts);
        return texts.Length > 0;
    }

    public IEnumerator<KeyValuePair<string, string>> GetEnumerator()
    {
        var variables = Environment.GetEnvironmentVariables()
            .GetEnumerator();
        while (variables.MoveNext())
            yield return new KeyValuePair<string, string>($"{variables.Key}", $"{variables.Value}");
    }

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    /// <summary>Text of the variable, or none if it is not set.</summary>
    private static string[] Texts(string key) =>
        // .NET gives null for an environment variable that is not set.
        new NullFallback<string, string[]>(
            Environment.GetEnvironmentVariable(key),
            text => [text],
            () => []
        ).Value();
}
