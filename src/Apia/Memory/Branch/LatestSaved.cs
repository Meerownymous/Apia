using Apia.Identity;

namespace Apia.Memory.Branch;

/// <summary>
/// The last entity staged under each id, so that a second save of an id replaces the first. What is
/// newly staged waits here until something asks, and is then folded into the entities already
/// resolved: a branch resolves the id of each entity it stages once, however often it is read from.
/// </summary>
public sealed class LatestSaved<T>(IIdentity<T> identity) : IEntitiesById<T>
{
    private readonly Queue<T> waiting = new();
    private readonly Dictionary<Guid, T> resolved = new();

    public IReadOnlyDictionary<Guid, T> Entities()
    {
        while (waiting.Count > 0)
            Resolve(waiting.Dequeue());
        return resolved;
    }

    public void Hold(T entity) => waiting.Enqueue(entity);

    public void Drop(Guid id)
    {
        // What is waiting is resolved first: an entity staged before this removal is dropped by it,
        // and leaving it in the queue would let it arrive afterwards and outlive the removal.
        Entities();
        resolved.Remove(id);
    }

    private void Resolve(T entity) => resolved[identity.Of(entity)] = entity;
}
