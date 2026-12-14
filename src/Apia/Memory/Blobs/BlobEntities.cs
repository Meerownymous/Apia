using System.Linq.Expressions;
using Apia.Memory.Store;
using Apia.Memory.Entities;
using OneOf;

namespace Apia.Memory.Blobs;

/// <summary>
/// Blobs, their details from the given entities and their raw data from the given
/// contents; a read by condition throws InvalidOperationException.
/// </summary>
public sealed class BlobEntities<TDetails>(IEntities<BlobHead<TDetails>> details, IContents contents)
    : IEntities<IBlob<TDetails>>
{
    public async Task<OneOf<IBlob<TDetails>, NotFound>> Entity(Guid id) =>
        await details.Entity(id) is { Value: BlobHead<TDetails> head }
            ? OneOf<IBlob<TDetails>, NotFound>.FromT0(
                StoredBlob(head, contents)
            )
            : new NotFound(id);

    public IAsyncEnumerable<IBlob<TDetails>> All() =>
        details.All()
            .Select(head => StoredBlob(head, contents));

    public IAsyncEnumerable<IBlob<TDetails>> Matching(params Expression<Func<IBlob<TDetails>, bool>>[] conditions) =>
        throw Refusal();

    /// <summary>The blob of the head, its raw data where the head locates it in the contents.</summary>
    private static IBlob<TDetails> StoredBlob(BlobHead<TDetails> head, IContents contents) =>
        new AsBlob<TDetails>(
            head.Details,
            new StoredContent(contents, head.Location)
        );

    /// <summary>The refusal of a read by condition.</summary>
    private static InvalidOperationException Refusal() =>
        new(
            $"IBlob<{typeof(TDetails).Name}> was read with a condition. A blob is read by id or as a whole: keep "
            + "what a use case searches by in an entity that refers to the blob by id, and let a scope over a "
            + "blob answer None for its condition, so that it decides by Includes."
        );
}
