namespace Apia.Memory.Branch;

/// <summary>One entity held under each id, whatever a caller keeps there.</summary>
public interface IEntitiesById<T>
{
    /// <summary>The entity held under each id, by id.</summary>
    IReadOnlyDictionary<Guid, T> Entities();
}
