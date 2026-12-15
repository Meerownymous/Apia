using Apia.Memory.Store;

namespace Apia.Tests.Counting;

/// <summary>The given store, noting the ids of every question it is asked, one entry per question.</summary>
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
