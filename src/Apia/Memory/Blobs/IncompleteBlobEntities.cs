using Apia.Memory.Entities;
using Apia.Memory.Store;
using OneOf;

namespace Apia.Memory.Blobs;

/// <summary>New blobs that still lack a piece of their raw data, read by id.</summary>
/// <remarks>Any other read throws InvalidOperationException.</remarks>
// It looks for the pieces among the stored ones, so that a branch doesn't go stale when others arrive.
public sealed class IncompleteBlobEntities<TDetails>(
    IEntities<BlobLocation<TDetails>> locations,
    IEntities<BlobPiece<TDetails>> pieces,
    IEntities<BlobPiece<TDetails>> storedPieces,
    IContents contents
)
    : EntitiesEnvelope<IncompleteNewBlob<IBlob<TDetails>>>(
        async id =>
        {
            var newestId = await storedPieces.Matching(piece => piece.BlobId == id)
                .OrderByDescending(piece => piece.ArrivedAt)
                .Select(piece => piece.Id)
                .Take(1)
                .ToListAsync();
            var isNew = newestId.Count > 0 && await locations.Entity(id) is { Value: NotFound };
            return isNew
                ? await IncompleteOrNotFound(id, newestId[0], pieces, contents)
                : new NotFound(id);
        },
        () => throw ForbiddenReadException(),
        _ => throw ForbiddenReadException()
    )
{
    private static Task<OneOf<IncompleteNewBlob<IBlob<TDetails>>, NotFound>> IncompleteOrNotFound(
        Guid id, Guid newestId, IEntities<BlobPiece<TDetails>> pieces, IContents contents
    ) =>
        pieces.Entity(newestId)
            .Match(
                OneOf<IncompleteNewBlob<IBlob<TDetails>>, NotFound> (piece) =>
                    IncompleteBlob(
                        new AsBlob<TDetails>(
                            piece.Details,
                            new LambdaContent(() => contents.RawData(piece.Id))
                        )
                    ),
                _ => new NotFound(id)
            );

    private static IncompleteNewBlob<IBlob<TDetails>> IncompleteBlob(IBlob<TDetails> newest) =>
        scopes =>
            scopes.Scope<IBlob<TDetails>>()
                .Match(scope => scope.CanRead(newest), _ => true)
                    ? [newest]
                    : [];

    private static InvalidOperationException ForbiddenReadException() =>
        new($"The incomplete blobs of {typeof(TDetails).Name} were read without an id. Read each one by its id.");
}
