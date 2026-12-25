using System.Text.Json;

namespace Apia.File;

/// <summary>Entities as System.Text.Json writes them, each on one line.</summary>
public sealed class SystemTextEntityJson<T> : EntityJsonEnvelope<T>
{
    /// <summary>The JSON of entities, whose property names are read in any mix of capitals and small letters.</summary>
    public SystemTextEntityJson()
        : this(
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true }
        )
    {
    }

    private SystemTextEntityJson(JsonSerializerOptions options)
        : base(
            body =>
                Entity(
                    JsonSerializer.Deserialize<T>(body, options)
                ),
            entity => JsonSerializer.SerializeToUtf8Bytes(entity, options)
        )
    {
    }

    /// <summary>The entity, refused if the line has none.</summary>
    private static T Entity(T? entity) =>
        // System.Text.Json answers null for the JSON literal null.
#pragma warning disable STRICT1016
        entity == null
            ? throw new InvalidOperationException(
                $"A line of the file holding {typeof(T).Name} entities held no entity at all."
            )
            : entity;
#pragma warning restore STRICT1016
}
