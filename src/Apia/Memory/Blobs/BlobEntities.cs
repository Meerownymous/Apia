using System.Linq.Expressions;
using Apia.Memory.Store;
using Apia.Memory.Entities;
using OneOf;

namespace Apia.Memory.Blobs;

/// <summary>
/// The blobs over details of type TDetails, their details from the given entities and their raw data from the given
/// contents; a read by condition throws InvalidOperationException.
/// </summary>
public sealed class BlobEntities<TDetails>(IEntities<BlobHead<TDetails>> details, IContents contents)
    : IEntities<AsBlob<TDetails>>
{
    public async Task<OneOf<AsBlob<TDetails>, NotFound>> Entity(Guid id) =>
        await details.Entity(id) is { Value: BlobHead<TDetails> head }
            ? AsBlob(head, contents)
            : new NotFound(id);

    public IAsyncEnumerable<AsBlob<TDetails>> All() =>
        details.All()
            .Select(head => AsBlob(head, contents));

    public IAsyncEnumerable<AsBlob<TDetails>> Matching(params Expression<Func<AsBlob<TDetails>, bool>>[] conditions) =>
        throw Refusal();

    private static AsBlob<TDetails> AsBlob(BlobHead<TDetails> head, IContents contents) =>
        new(
            head.Details,
            new StoredContent(contents, head.Location)
        );

    /// <summary>The refusal of a read by condition.</summary>
    private static InvalidOperationException Refusal() =>
        new(
            $"AsBlob<{typeof(TDetails).Name}> was read with a condition. A blob is read by id or as a whole: keep "
            + "what a use case searches by in an entity that refers to the blob by id, and let a scope over a "
            + "blob type answer None for its condition, so that it decides by Includes."
        );
}
