using Apia.Kinds;
using Apia.Memory;
using Apia.Memory.Entities;
using Apia.Query;

namespace Apia.Memory.Blobs;

/// <summary>The given recall, which gives back blobs as well.</summary>
public sealed class BlobRecall<TDetails>(PresetKindValues<Func<IRecall, IEntities<IBlob<TDetails>>>> recallAsBlobs, IRecall inner) : IRecall
{
    public IAsyncEnumerable<T> Aggregate<T>(IAggregateQuery<T> query) =>
        inner.Aggregate(
            new RecallDecoratingAggregateQuery<T>(recall => new BlobRecall<TDetails>(recallAsBlobs, recall), query)
        );

    public Task<T> Projection<T>(IProjectionQuery<T> query) =>
        inner.Projection(
            new RecallDecoratingProjectionQuery<T>(recall => new BlobRecall<TDetails>(recallAsBlobs, recall), query)
        );

    public IEntities<T> Entities<T>() =>
        recallAsBlobs.KeptValue<Func<IRecall, IEntities<T>>>()
            .Match(recallAsEntities => recallAsEntities(inner), _ => inner.Entities<T>());
}
