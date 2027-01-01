using System.Linq.Expressions;
using Apia.Identity;
using Apia.Memory.Entities;
using Apia.Memory.Store;
using OneOf;

namespace Apia.Memory.Blobs;

/// <summary>Blobs with details from the given entities and raw data from the contents.</summary>
/// <remarks>A read by condition throws InvalidOperationException.</remarks>
// It looks for the pieces of an unfinished blob among the stored ones, so that a branch doesn't go stale when others arrive.
public sealed class BlobEntities<TDetails>(
    IIdentity<TDetails> identity,
    IEntities<TDetails> details,
    IEntities<BlobLocation<TDetails>> locations,
    IEntities<BlobPiece<TDetails>> pieces,
    IEntities<BlobPiece<TDetails>> storedPieces,
    IContents contents
)
    : EntitiesEnvelope<IBlob<TDetails>>(
        async id =>
        {
            var finished = await FinishedBlob(id, details, locations, contents);
            var known = finished is { Value: NotFound }
                ? await UnfinishedBlob(id, pieces, storedPieces)
                : finished;
            return known is { Value: NotFound }
                ? await FinishedBlob(id, details, locations, contents)
                : known;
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
    private static async Task<OneOf<IBlob<TDetails>, NotFound>> FinishedBlob(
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

    private static async Task<OneOf<IBlob<TDetails>, NotFound>> UnfinishedBlob(
        Guid id, IEntities<BlobPiece<TDetails>> pieces, IEntities<BlobPiece<TDetails>> storedPieces
    )
    {
        var arrived = await storedPieces.Matching(piece => piece.BlobId == id)
            .OrderByDescending(piece => piece.ArrivedAt)
            .Select(piece => piece.Id)
            .ToListAsync();
        return arrived.Count > 0
            ? await pieces.Entity(arrived[0])
                .Match(
                    piece =>
                        OneOf<IBlob<TDetails>, NotFound>.FromT0(
                            new AsBlob<TDetails>(
                                piece.Details,
                                new MissingContent(id)
                            )
                        ),
                    _ => new NotFound(id)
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
