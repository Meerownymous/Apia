namespace Apia;

/// <summary>
/// The entities a branch has staged for saving, one per id. Staging goes through here, so the id of an
/// entity is resolved once, when the entity is first asked about, and the answer stands until that id is
/// staged or dropped again.
/// </summary>
public interface ILatestSaved<T> where T : notnull
{
    /// <summary>
    /// The last entity staged under each id, by id. This is where the ids of what is newly staged are
    /// resolved, so an entity of a type no identity was given for is refused by the read or the commit
    /// that asks about it, while a use case may go on staging.
    /// </summary>
    IReadOnlyDictionary<Guid, T> Entities();

    /// <summary>
    /// Stages the given entity, outweighing whatever stands under its id, a removal included. Its id is
    /// resolved by the first <see cref="Entities"/> that asks about it.
    /// </summary>
    void Stage(T entity);

    /// <summary>
    /// Drops whatever is staged under the given id, so that a removal staged after a save outweighs
    /// it. The branch remembers the removal itself; this only forgets what it would have written.
    /// </summary>
    void Drop(Guid id);
}
