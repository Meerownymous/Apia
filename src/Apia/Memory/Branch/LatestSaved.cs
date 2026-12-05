using Apia.Identity;

namespace Apia.Memory.Branch;

/// <summary>The last entity staged under each id, resolving each id once however often it is read.</summary>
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
        // What waits is resolved first, so an entity staged before this removal is dropped by it.
        Entities();
        resolved.Remove(id);
    }

    private void Resolve(T entity) => resolved[identity.Of(entity)] = entity;
}
