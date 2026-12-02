using System.Text.Json;

namespace Apia.File;

/// <summary>
/// An entity written as JSON on a single line. Indentation is left out rather than chosen for looks: a
/// line is what the index at the head of a type's file points at, and an entity spread over several
/// lines would make the file's own structure unreadable to anything but a parse of all of it.
/// </summary>
public sealed class EntityJson<T> : IEntityJson<T> where T : notnull
{
    private readonly JsonSerializerOptions options = new() { PropertyNameCaseInsensitive = true };

    public T Entity(byte[] body)
        => JsonSerializer.Deserialize<T>(body, options)
           ?? throw new InvalidOperationException(
               $"A line of the file holding {typeof(T).Name} entities held no entity at all.");

    public byte[] Body(T entity) => JsonSerializer.SerializeToUtf8Bytes(entity, options);
}
