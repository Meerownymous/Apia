using Apia.Memory.Store;

namespace Apia.Tests.Counting;

/// <summary>The given store, noting its entity at every read of all entities.</summary>
public sealed class AllReadNotingStore<T>(IStore<T> inner, List<Type> allReads)
    : StoreEnvelope<T>(
        inner.Entity,
        inner.Versions,
        () =>
        {
            allReads.Add(typeof(T));
            return inner.All();
        },
        inner.Matching,
        inner.Write
    );
