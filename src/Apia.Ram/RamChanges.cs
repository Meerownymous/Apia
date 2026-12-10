using System.Collections.Concurrent;
using Apia.Memory.Store;

namespace Apia.Ram;

/// <summary>
/// A writing that puts the saved entities among the given ones, each under a fresh version, and takes the removed ids
/// out.
/// </summary>
public sealed class RamChanges<T>(
    ConcurrentDictionary<Guid, Versioned<T>> entities,
    IReadOnlyCollection<KeyValuePair<Guid, T>> saved,
    IReadOnlyCollection<Guid> removed
)
    : WritingEnvelope(() =>
    {
        foreach (var entity in saved)
            entities[entity.Key] = new Versioned<T>(entity.Value, Guid.NewGuid());
        foreach (var id in removed)
            entities.TryRemove(id, out _);
        return Task.CompletedTask;
    });
