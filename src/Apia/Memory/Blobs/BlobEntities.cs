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
    IRecall recall,
    IContents contents
)
    : EntitiesEnvelope<IBlob<TDetails>>(
        async id =>
        {
            var located = recall.Entities<BlobLocation<TDetails>>()
                .Entity(id);
            var detailed = details.Entity(id);
            await Task.WhenAll(located, detailed);
            return await detailed is { Value: TDetails found }
                ? OneOf<IBlob<TDetails>, NotFound>.FromT0(
                    BlobAtLocation(id, found, () => located, recall, contents)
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
                            recall.Entities<BlobLocation<TDetails>>()
                                .Entity(
                                    identity.Of(found)
                                ),
                        recall,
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
        IRecall recall,
        IContents contents
    ) =>
        new StoredBlob<TDetails>(id, found, location, recall, contents);

    private static InvalidOperationException ForbiddenConditionException() =>
        new(
            $"IBlob<{typeof(TDetails).Name}> was read with a condition. A blob is read by id or as a whole: read "
            + $"its details by condition with Matching<{typeof(TDetails).Name}>, and each blob by their id."
        );
}
