namespace Apia.Memory.Branch;

/// <summary>One entity held under each id, each id resolved once.</summary>
public interface IEntitiesById<T>
{
    /// <summary>The entity held under each id, resolving the ids of newly held entities here.</summary>
    IReadOnlyDictionary<Guid, T> Entities();

    /// <summary>
    /// Takes the given entity, outweighing whatever stands under its id; the id resolves with the next
    /// <c>Entities()</c>.
    /// </summary>
    void Hold(T entity);

    /// <summary>Forgets whatever is held under the given id.</summary>
    void Drop(Guid id);
}
