using Apia.Memory.Store;

namespace Apia.Tests.Counting;

/// <summary>Store that notes its kind of entity each time all entities are read.</summary>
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
