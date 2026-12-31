using Apia.Identity;
using Apia.Indexes;
using Apia.Memory;
using Apia.Memory.Blobs;
using Apia.Memory.Blueprint;
using Apia.Memory.Branch.Counts;
using Apia.Memory.Entities;
using Apia.Memory.Store;

namespace Apia.Tests.Storing;

/// <summary>Feature that hides the entities with this value, by a condition.</summary>
public sealed class ValueHidingFeature(string member, object value) : IFeature
{
    public IIdentities Identities<T>() => new EmptyIdentities();

    public IIndexes Indexes<T>() => new EmptyIndexes();

    public IMemory Imprinted<T>(IIdentities identities, IMemory memory, IContents contents) => memory;

    public IStore<T> Imprinted<T>(IStore<T> store, ICountedReads reads, ICommitCounts counts) =>
        new ValueHidingStore<T>(
            new EntityHidingStore<T>(
                store,
                new HasOtherValue<T>(member, value)
            ),
            new HasOtherValue<T>(member, value)
        );

    /// <summary>Store that gives a stream of only the entities that meet the condition.</summary>
    private sealed class ValueHidingStore<T>(IStore<T> inner, ICondition<T> visible)
        : StoreEnvelope<T>(
            inner.Entity,
            inner.Versions,
            () => inner.Matching(visible.Statement()),
            conditions => inner.Matching([.. conditions, visible.Statement()]),
            inner.Write
        );
}
