using System.Linq.Expressions;
using Apia.Identity;
using Apia.Memory.Entities;
using Apia.Memory.Store;
using OneOf;

namespace Apia.Memory.Blobs;

/// <summary>Blobs with details from the given entities and raw data from the contents.</summary>
/// <remarks>A read by condition throws InvalidOperationException.</remarks>
public sealed class BlobEntities<TDetails>(
    IIdentity<TDetails> identity,
    IEntities<TDetails> details,
    IEntities<BlobLocation<TDetails>> locations,
    IContents contents
)
    : EntitiesEnvelope<IBlob<TDetails>>(
        async id =>
        {
            // A caller who reads one blob by id mostly opens it, so its location is read at the same time.
            var located = locations.Entity(id);
            return await details.Entity(id) is { Value: TDetails found }
                ? OneOf<IBlob<TDetails>, NotFound>.FromT0(
                    BlobAtLocation(id, found, () => located, locations, contents)
                )
                : new NotFound(id);
        },
        () =>
            details.All()
                .Select(found =>
                    BlobAtLocation(
                        identity.Of(found),
                        found,
                        () =>
                            locations.Entity(
                                identity.Of(found)
                            ),
                        locations,
                        contents
                    )
                ),
        _ => throw ForbiddenConditionException()
    )
{
    private static IBlob<TDetails> BlobAtLocation(
        Guid id,
        TDetails found,
        Func<Task<OneOf<BlobLocation<TDetails>, NotFound>>> location,
        IEntities<BlobLocation<TDetails>> locations,
        IContents contents
    ) =>
        new AsBlob<TDetails>(
            found,
            new LocatedContent<TDetails>(id, found, location, locations, contents)
        );

    private static InvalidOperationException ForbiddenConditionException() =>
        new(
            $"IBlob<{typeof(TDetails).Name}> was read with a condition. A blob is read by id or as a whole: read "
            + $"its details by condition with Matching<{typeof(TDetails).Name}>, and each blob by their id."
        );
}
