using Apia.Memory.Store;

namespace Apia.Tests.Counting;

/// <summary>The given store, which notes the ids of every read, with one entry for each read.</summary>
public sealed class IdNotingStore<T>(IStore<T> inner, List<IReadOnlyCollection<Guid>> askedIds)
    : StoreEnvelope<T>(
        id =>
        {
            askedIds.Add(new[] { id });
            return inner.Entity(id);
        },
        ids =>
        {
            askedIds.Add(ids);
            return inner.Versions(ids);
        },
        inner.All,
        inner.Matching,
        inner.Write
    );
