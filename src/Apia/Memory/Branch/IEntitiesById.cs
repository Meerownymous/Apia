namespace Apia.Memory.Branch;

/// <summary>
/// One entity held under each id, whatever a caller keeps there. An id is resolved once, when the
/// entity under it is first asked about, and that answer stands until the id is held or dropped again.
/// </summary>
public interface IEntitiesById<T>
{
    /// <summary>
    /// The entity held under each id, by id. This is where the ids of what is newly held are resolved,
    /// so an entity of a type no identity was given for is refused by the read or the commit that asks
    /// about it, while a caller may go on handing entities over.
    /// </summary>
    IReadOnlyDictionary<Guid, T> Entities();

    /// <summary>
    /// Takes the given entity, outweighing whatever stands under its id. Its id is resolved by the
    /// first <see cref="Entities"/> that asks about it.
    /// </summary>
    void Hold(T entity);

    /// <summary>
    /// Drops whatever is held under the given id. What a caller remembers of the drop is its own
    /// business; this only forgets the entity.
    /// </summary>
    void Drop(Guid id);
}
