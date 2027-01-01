using System.Linq.Expressions;
using Apia.Identity;
using Apia.Memory.Entities;
using Apia.Memory.Store;
using OneOf;

namespace Apia.Memory.Blobs;

/// <summary>Whole blobs with details from the given entities and raw data from the contents.</summary>
/// <remarks>A read by condition throws InvalidOperationException.</remarks>
public sealed class BlobEntities<TDetails>(
    IIdentity<TDetails> identity,
    IEntities<TDetails> details,
    IEntities<BlobLocation<TDetails>> locations,
    IContents contents
)
    : EntitiesEnvelope<IBlob<TDetails>>(
        id => WholeBlob(id, details, locations, contents),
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
    private static async Task<OneOf<IBlob<TDetails>, NotFound>> WholeBlob(
        Guid id, IEntities<TDetails> details, IEntities<BlobLocation<TDetails>> locations, IContents contents
    )
    {
        var located = locations.Entity(id);
        var detailed = details.Entity(id);
        await Task.WhenAll(located, detailed);
        return await detailed is { Value: TDetails found }
            ? OneOf<IBlob<TDetails>, NotFound>.FromT0(
                BlobAtLocation(id, found, () => located, locations, contents)
            )
            : new NotFound(id);
    }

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
