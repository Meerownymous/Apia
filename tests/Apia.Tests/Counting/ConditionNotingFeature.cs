using System.Linq.Expressions;
using Apia.Identity;
using Apia.Kinds;
using Apia.Memory;
using Apia.Memory.Blueprint;
using Apia.Memory.Branch.Counts;
using Apia.Memory.Store;

namespace Apia.Tests.Counting;

/// <summary>A feature whose store notes the conditions of every narrowed read of the entity, one entry per read.</summary>
public sealed class ConditionNotingFeature(List<string> askedConditions) : IFeature
{
    public IIdentities Identities<T>() => new EmptyIdentities();

    public IMemory Imprinted<T>(IIdentities identities, IMemory memory) => memory;

    public IStores Imprinted<T>(IStores stores, ICountedReads reads, ICommitCounts counts) =>
        new ConditionNotingStores<T>(stores, askedConditions);

    /// <summary>The given stores, whose store of the entity notes the conditions of every narrowed read.</summary>
    private sealed class ConditionNotingStores<TEntity>(IStores inner, List<string> askedConditions) : IStores
    {
        private readonly ComparedOwnKind<IStore<TEntity>> storeKind = new();

        public IStore<T> Store<T>() =>
            storeKind.Value(
                this,
                static stores => stores.NotingStore(),
                static stores => stores.Inner<T>()
            );

        /// <summary>The store of the entity, noting the conditions of every narrowed read.</summary>
        private IStore<TEntity> NotingStore() => new ConditionNotingStore<TEntity>(inner.Store<TEntity>(), askedConditions);

        /// <summary>The inner store of another entity.</summary>
        private IStore<T> Inner<T>() => inner.Store<T>();
    }

    /// <summary>The given store, noting the conditions of every narrowed read as one text.</summary>
    private sealed class ConditionNotingStore<T>(IStore<T> inner, List<string> askedConditions)
        : StoreEnvelope<T>(
            inner.Entity,
            inner.Versions,
            inner.All,
            conditions =>
            {
                lock (askedConditions)
                    askedConditions.Add(
                        Text(conditions)
                    );
                return inner.Matching(conditions);
            },
            inner.Write
        )
    {
        /// <summary>The conditions as one text, joined by commas.</summary>
        private static string Text(IEnumerable<Expression<Func<T, bool>>> conditions) =>
            string.Join(", ", conditions);
    }
}
