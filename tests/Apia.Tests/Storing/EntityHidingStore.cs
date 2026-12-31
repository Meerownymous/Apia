using Apia.Memory.Entities;
using Apia.Memory.Store;

namespace Apia.Tests.Storing;

/// <summary>Store that gives an entity by id only if it meets the condition.</summary>
public sealed class EntityHidingStore<T>(IStore<T> inner, ICondition<T> visible)
    : StoreEnvelope<T>(
        async id =>
            await inner.Entity(id) is { Value: Versioned<T> found } && IsVisible(visible, found.Entity)
                ? found
                : new NotFound(id),
        inner.Versions,
        inner.All,
        inner.Matching,
        inner.Write
    )
{
    private static bool IsVisible(ICondition<T> visible, T entity) =>
        visible.Statement()
            .Compile()
            .Invoke(entity);
}
