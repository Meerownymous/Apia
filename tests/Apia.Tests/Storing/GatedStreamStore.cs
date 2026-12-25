using Apia.Memory.Store;

namespace Apia.Tests.Storing;

/// <summary>The given store, whose stream of all entities stops after the first one until the gate opens.</summary>
// It signals when the first entity is there.
public sealed class GatedStreamStore<T>(TaskCompletionSource begun, Task gate, IStore<T> inner)
    : StoreEnvelope<T>(
        inner.Entity,
        inner.Versions,
        () => GatedEntities(begun, gate, inner.All()),
        inner.Matching,
        inner.Write
    )
{
    /// <summary>The entities, with a signal at the first one and a wait at the gate after it.</summary>
    private static async IAsyncEnumerable<T> GatedEntities(TaskCompletionSource begun, Task gate, IAsyncEnumerable<T> entities)
    {
        await foreach (var entity in entities)
        {
            begun.TrySetResult();
            yield return entity;
            await gate;
        }
    }
}
