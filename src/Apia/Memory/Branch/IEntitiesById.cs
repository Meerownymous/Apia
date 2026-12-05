namespace Apia.Memory.Branch;

/// <summary>One entity held under each id, each id resolved once, when first asked about.</summary>
public interface IEntitiesById<T>
{
    /// <summary>The entity held under each id, by id, resolving the ids of newly held entities here.</summary>
    IReadOnlyDictionary<Guid, T> Entities();

    /// <summary>Takes the given entity, outweighing whatever stands under its id.</summary>
    void Hold(T entity);

    /// <summary>Forgets whatever is held under the given id.</summary>
    void Drop(Guid id);
}
