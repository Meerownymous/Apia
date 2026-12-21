using System.Text.Json;

namespace SocialNetwork.Backend;

/// <summary>Stored JSON as System.Text.Json reads it, which refuses a row that holds JSON null.</summary>
public sealed class SystemTextJson<T> : IStoredJson<T>
{
    public T Entity(string json) =>
        Entity(
            JsonSerializer.Deserialize<T>(json)
        );

    /// <summary>The entity that a row holds, refusing a row that holds none.</summary>
    private static T Entity(T? entity) =>
        // System.Text.Json answers null for the JSON literal null.
#pragma warning disable STRICT1016
        entity == null
            ? throw new InvalidOperationException($"A {typeof(T).Name.ToLowerInvariant()} was stored as JSON null.")
            : entity;
#pragma warning restore STRICT1016
}
