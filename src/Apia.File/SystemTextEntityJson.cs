using System.Text.Json;
using Apia.Null;

namespace Apia.File;

/// <summary>Entities as System.Text.Json writes them, each on one line.</summary>
public sealed class SystemTextEntityJson<T> : EntityJsonEnvelope<T>
{
    /// <summary>JSON whose property names are read in any mix of capitals and small letters.</summary>
    public SystemTextEntityJson()
        : this(new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
    {
    }

    private SystemTextEntityJson(JsonSerializerOptions options)
        : base(
            body =>
                // The JSON literal null holds no entity.
                new NullFallback<T, T>(
                    JsonSerializer.Deserialize<T>(body, options),
                    entity => entity,
                    () => throw new InvalidOperationException(
                        $"A line of the file holding {typeof(T).Name} entities held no entity at all."
                    )
                ).Value(),
            entity => JsonSerializer.SerializeToUtf8Bytes(entity, options)
        )
    {
    }
}
