using System.Text.Json;

namespace Apia.File;

/// <summary>Entities as System.Text.Json writes them on one line; an entity needs a shape it reads back.</summary>
public sealed class SystemTextEntityJson<T> : EntityJsonEnvelope<T>
{
    /// <summary>The JSON whose names are read in capitals and small letters alike.</summary>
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

    /// <summary>The entity that a line holds, refusing a line that holds none.</summary>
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
