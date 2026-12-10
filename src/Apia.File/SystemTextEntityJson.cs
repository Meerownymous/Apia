using System.Text.Json;

namespace Apia.File;

/// <summary>
/// An entity as System.Text.Json writes it on a single line; a stored entity needs a shape System.Text.Json
/// round-trips.
/// </summary>
public sealed class SystemTextEntityJson<T> : IEntityJson<T>
{
    private readonly JsonSerializerOptions options = new() { PropertyNameCaseInsensitive = true };

    public T Entity(byte[] body) =>
        JsonSerializer.Deserialize<T>(body, options)
            ?? throw new InvalidOperationException(
                $"A line of the file holding {typeof(T).Name} entities held no entity at all."
            );

    public byte[] Body(T entity) => JsonSerializer.SerializeToUtf8Bytes(entity, options);
}
