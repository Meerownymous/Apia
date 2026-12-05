using System.Text.Json;

namespace Apia.File;

/// <summary>An entity as JSON on a single line.</summary>
public sealed class EntityJson<T> : IEntityJson<T>
{
    private readonly JsonSerializerOptions options = new() { PropertyNameCaseInsensitive = true };

    public T Entity(byte[] body)
        => JsonSerializer.Deserialize<T>(body, options)
           ?? throw new InvalidOperationException(
               $"A line of the file holding {typeof(T).Name} entities held no entity at all.");

    public byte[] Body(T entity) => JsonSerializer.SerializeToUtf8Bytes(entity, options);
}
