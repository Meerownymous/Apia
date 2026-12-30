using System.Text.Json;
using Apia.Null;

namespace Apia.File;

/// <summary>Entities in the JSON of System.Text.Json, each on one line.</summary>
public sealed class SystemTextEntityJson<T> : EntityJsonEnvelope<T>
{
    /// <summary>JSON whose property names can be read in any mix of upper and lower case.</summary>
    public SystemTextEntityJson()
        : this(new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
    {
    }

    private SystemTextEntityJson(JsonSerializerOptions options)
        : base(
            body =>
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
