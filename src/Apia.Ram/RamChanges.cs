using System.Collections.Concurrent;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Store;

namespace Apia.Ram;

/// <summary>The changes of one entity type kept in process, held back until the memory's commit writes them.</summary>
public sealed class RamChanges<T>(
    ConcurrentDictionary<Guid, Versioned<T>> entities,
    IReadOnlyCollection<KeyValuePair<Guid, T>> saved,
    IReadOnlyCollection<Guid> removed
)
    : IWriting
{
    public Task Write()
    {
        foreach (var entity in saved)
            entities[entity.Key] = new Versioned<T>(entity.Value, Guid.NewGuid());
        foreach (var id in removed)
            entities.TryRemove(id, out _);
        return Task.CompletedTask;
    }
}
