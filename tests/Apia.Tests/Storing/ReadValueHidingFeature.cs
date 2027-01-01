using Apia.Identity;
using Apia.Indexes;
using Apia.Memory;
using Apia.Memory.Blobs;
using Apia.Memory.Blueprint;
using Apia.Memory.Branch.Counts;
using Apia.Memory.Entities;
using Apia.Memory.Store;
using Replycate;

namespace Apia.Tests.Storing;

/// <summary>Feature that hides the entities with this value, once they are read.</summary>
public sealed class ReadValueHidingFeature(string member, object value) : IFeature
{
    public IIdentities Identities<T>() => new EmptyIdentities();

    public IIndexes Indexes<T>() => new EmptyIndexes();

    public IMemory Imprinted<T>(IIdentities identities, IMemory memory, IContents contents) => memory;

    public IStore<T> Imprinted<T>(IStore<T> store, ICountedReads reads, ICommitCounts counts) =>
        new ReadValueHidingStore<T>(
            store,
            new HasOtherValue<T>(member, value)
        );

    /// <summary>Store that gives only the entities that meet the condition.</summary>
    private sealed class ReadValueHidingStore<T>(IStore<T> inner, ICondition<T> visible)
        : StoreEnvelope<T>(
            async id =>
                await inner.Entity(id) is { Value: Versioned<T> found } && IsVisible(visible, found.Entity)
                    ? found
                    : new NoSuch<Guid>(id),
            inner.Versions,
            () => 
                inner.All()
                    .Where(entity => IsVisible(visible, entity)),
            conditions => 
                inner.Matching(conditions)
                    .Where(entity => IsVisible(visible, entity)),
            inner.Write
        )
    {
        private static bool IsVisible(ICondition<T> visible, T entity) =>
            visible.Statement()
                .Compile()
                .Invoke(entity);
    }
}
