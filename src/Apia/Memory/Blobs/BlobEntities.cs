using System.Linq.Expressions;
using Apia.Identity;
using Apia.Memory.Entities;
using Apia.Memory.Store;
using OneOf;

namespace Apia.Memory.Blobs;

/// <summary>
/// Blobs, their details from the given entities and their raw data from the given contents, under the location the
/// given locations keep for each: a blob read by id reads its location beside its details, a blob read as a whole when
/// it is opened. A read by condition throws InvalidOperationException.
/// </summary>
public sealed class BlobEntities<TDetails>(
    IIdentity<TDetails> identity,
    IEntities<TDetails> details,
    IEntities<BlobLocation<TDetails>> locations,
    IContents contents
)
    : IEntities<IBlob<TDetails>>
{
    public async Task<OneOf<IBlob<TDetails>, NotFound>> Entity(Guid id)
    {
        // A blob read by id is mostly opened, so its location is read beside its details.
        var located = locations.Entity(id);
        return await details.Entity(id) is { Value: TDetails found }
            ? OneOf<IBlob<TDetails>, NotFound>.FromT0(
                Blob(id, found, () => located, locations, contents)
            )
            : new NotFound(id);
    }

    public IAsyncEnumerable<IBlob<TDetails>> All() =>
        details.All()
            .Select(found =>
                Blob(
                    identity.Of(found),
                    found,
                    () =>
                        locations.Entity(
                            identity.Of(found)
                        ),
                    locations,
                    contents
                )
            );

    public IAsyncEnumerable<IBlob<TDetails>> Matching(params Expression<Func<IBlob<TDetails>, bool>>[] conditions) =>
        throw Refusal();

    /// <summary>The blob of the given details, its raw data under the location the given function reads.</summary>
    private static AsBlob<TDetails> Blob(
        Guid id,
        TDetails found,
        Func<Task<OneOf<BlobLocation<TDetails>, NotFound>>> location,
        IEntities<BlobLocation<TDetails>> locations,
        IContents contents
    ) =>
        new(
            found,
            new LocatedContent<TDetails>(id, found, location, locations, contents)
        );

    /// <summary>The refusal of a read by condition.</summary>
    private static InvalidOperationException Refusal() =>
        new(
            $"IBlob<{typeof(TDetails).Name}> was read with a condition. A blob is read by id or as a whole: read "
            + $"its details by condition with Matching<{typeof(TDetails).Name}>, and each blob by their id."
        );
}
