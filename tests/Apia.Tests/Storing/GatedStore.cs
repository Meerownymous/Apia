using Apia.Memory.Store;

namespace Apia.Tests.Storing;

/// <summary>The given store, whose reads by id wait until the gate opens.</summary>
public sealed class GatedStore<T>(Task gate, IStore<T> inner)
    : StoreEnvelope<T>(
        async id =>
        {
            await gate;
            return await inner.Entity(id);
        },
        inner.Versions,
        inner.All,
        inner.Matching,
        inner.Write
    );
