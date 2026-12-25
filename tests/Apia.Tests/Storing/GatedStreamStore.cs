using Apia.Memory.Store;

namespace Apia.Tests.Storing;

/// <summary>A store whose All stream signals its first entity and reads past it once the gate opens.</summary>
public sealed class GatedStreamStore<T>(TaskCompletionSource begun, Task gate, IStore<T> inner)
    : StoreEnvelope<T>(
        inner.Entity,
        inner.Versions,
        () => GatedEntities(begun, gate, inner.All()),
        inner.Matching,
        inner.Write
    )
{
    /// <summary>The entities, the first of them signalled and the rest behind the gate.</summary>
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
