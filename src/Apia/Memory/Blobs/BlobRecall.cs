using Apia.Memory;
using Apia.Memory.Entities;
using Apia.Query;

namespace Apia.Memory.Blobs;

/// <summary>The given recall, giving back blobs over details of type TDetails as well, their raw data from the given contents.</summary>
public sealed class BlobRecall<TDetails>(IContents contents, IRecall inner) : IRecall
{
    public IAsyncEnumerable<T> Aggregate<T>(IAggregateQuery<T> query) =>
        inner.Aggregate(
            new RecallDecoratingAggregateQuery<T>(recall => new BlobRecall<TDetails>(contents, recall), query)
        );

    public Task<T> Projection<T>(IProjectionQuery<T> query) =>
        inner.Projection(
            new RecallDecoratingProjectionQuery<T>(recall => new BlobRecall<TDetails>(contents, recall), query)
        );

    public IEntities<T> Entities<T>() =>
        new AsRecall(
            new AllBlobEntities<TDetails>(contents, inner)
        )
            .Entities<T>();
}
