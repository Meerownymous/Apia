using Apia.Memory.Store;

namespace Apia.Tests.Storing;

/// <summary>A store whose point reads wait until the gate opens; every other call goes straight through.</summary>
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
