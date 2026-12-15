using Apia.Identity;
using Apia.Memory;
using Apia.Memory.Entities;
using Apia.Query;

namespace Apia.Memory.Blobs;

/// <summary>
/// The given recall, giving back blobs as well, their ids from the given identity of their details and their raw data
/// from the given contents.
/// </summary>
public sealed class BlobRecall<TDetails>(IIdentity<TDetails> identity, IContents contents, IRecall inner) : IRecall
{
    public IAsyncEnumerable<T> Aggregate<T>(IAggregateQuery<T> query) =>
        inner.Aggregate(
            new RecallDecoratingAggregateQuery<T>(recall => new BlobRecall<TDetails>(identity, contents, recall), query)
        );

    public Task<T> Projection<T>(IProjectionQuery<T> query) =>
        inner.Projection(
            new RecallDecoratingProjectionQuery<T>(recall => new BlobRecall<TDetails>(identity, contents, recall), query)
        );

    public IEntities<T> Entities<T>() =>
        new AsRecall(
            new AllBlobEntities<TDetails>(identity, contents, inner)
        ).Entities<T>();
}
