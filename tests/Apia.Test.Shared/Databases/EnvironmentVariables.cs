using System.Collections;
using System.Diagnostics.CodeAnalysis;

namespace Apia.Test.Shared.Databases;

/// <summary>The variables of the environment of the process, each read by its name when asked for.</summary>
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

    /// <summary>Whether the variable is set, its text handed out where it is.</summary>
    private static bool Found(string? text, out string value)
    {
        // Environment answers null for a variable that is not set.
#pragma warning disable STRICT1016
        value = text == null ? string.Empty : text;
        return text != null;
#pragma warning restore STRICT1016
    }
}
