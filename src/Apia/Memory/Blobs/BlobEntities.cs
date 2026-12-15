using System.Linq.Expressions;
using Apia.Identity;
using Apia.Memory.Entities;
using Apia.Memory.Store;
using OneOf;

namespace Apia.Memory.Blobs;

/// <summary>
/// Blobs, their details from the given entities and their raw data from the given contents, under the location the
/// given locations keep for each; a read by condition throws InvalidOperationException.
/// </summary>
public sealed class BlobEntities<TDetails>(
    IIdentity<TDetails> identity,
    IEntities<TDetails> details,
    IEntities<BlobLocation<TDetails>> locations,
    IContents contents
)
    : IEntities<IBlob<TDetails>>
{
    public async Task<OneOf<IBlob<TDetails>, NotFound>> Entity(Guid id) =>
        await details.Entity(id) is { Value: TDetails found }
            ? OneOf<IBlob<TDetails>, NotFound>.FromT0(
                Blob(id, found, locations, contents)
            )
            : new NotFound(id);

    public IAsyncEnumerable<IBlob<TDetails>> All() =>
        details.All()
            .Select(found =>
                Blob(
                    identity.Of(found),
                    found,
                    locations,
                    contents
                )
            );

    public IAsyncEnumerable<IBlob<TDetails>> Matching(params Expression<Func<IBlob<TDetails>, bool>>[] conditions) =>
        throw Refusal();

    /// <summary>The blob of the given details, its raw data located when it is first opened.</summary>
    private static AsBlob<TDetails> Blob(
        Guid id,
        TDetails found,
        IEntities<BlobLocation<TDetails>> locations,
        IContents contents
    ) =>
        new(
            found,
            new LocatedContent<TDetails>(id, found, locations, contents)
        );

    /// <summary>The refusal of a read by condition.</summary>
    private static InvalidOperationException Refusal() =>
        new(
            $"IBlob<{typeof(TDetails).Name}> was read with a condition. A blob is read by id or as a whole: read "
            + $"its details by condition with Matching<{typeof(TDetails).Name}>, and each blob by their id."
        );
}
