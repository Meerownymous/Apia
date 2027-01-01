using Apia.Sources;
using Apia.Memory;
using Apia.Memory.Entities;
using Apia.Query;

namespace Apia.Memory.Blobs;

/// <summary>Recall that reads blobs too.</summary>
public sealed class BlobRecall<TDetails>(
    PresetObjectSource<Func<IRecall, IEntities<IBlob<TDetails>>>> blobEntities,
    PresetObjectSource<Func<IRecall, IEntities<IncompleteNewBlob<IBlob<TDetails>>>>> incompleteBlobs,
    IRecall inner
)
    : IRecall
{
    public IAsyncEnumerable<T> Aggregate<T>(IAggregateQuery<T> query) =>
        inner.Aggregate(
            new RecallDecoratingAggregateQuery<T>(recall => new BlobRecall<TDetails>(blobEntities, incompleteBlobs, recall), query)
        );

    public Task<T> Projection<T>(IProjectionQuery<T> query) =>
        inner.Projection(
            new RecallDecoratingProjectionQuery<T>(recall => new BlobRecall<TDetails>(blobEntities, incompleteBlobs, recall), query)
        );

    public IEntities<T> Entities<T>() =>
        blobEntities.Object<Func<IRecall, IEntities<T>>>()
            .Match(
                recallAsEntities => recallAsEntities(inner),
                _ =>
                    incompleteBlobs.Object<Func<IRecall, IEntities<T>>>()
                        .Match(recallAsEntities => recallAsEntities(inner), _ => inner.Entities<T>())
            );
}
