using Apia.Memory.Entities;
using OneOf;
using Replycate;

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
            var firstId = await storedPieces.Matching(piece => piece.BlobId == id)
                .OrderBy(piece => piece.ArrivedAt)
                .Select(piece => piece.Id)
                .Take(1)
                .ToListAsync();
            var isNew = firstId.Count > 0 && await locations.Entity(id) is { Value: NoSuch<Guid> };
            return isNew
                ? await IncompleteOrNotFound(id, firstId[0], pieces, contents)
                : new NoSuch<Guid>(id);
        },
        () => throw ForbiddenReadException(),
        _ => throw ForbiddenReadException()
    )
{
    private static Task<OneOf<IncompleteNewBlob<IBlob<TDetails>>, NoSuch<Guid>>> IncompleteOrNotFound(
        Guid id, Guid firstId, IEntities<BlobPiece<TDetails>> pieces, IContents contents
    ) =>
        pieces.Entity(firstId)
            .Match(
                OneOf<IncompleteNewBlob<IBlob<TDetails>>, NoSuch<Guid>> (piece) =>
                    IncompleteBlob(
                        new AsBlob<TDetails>(
                            piece.Details,
                            new LambdaContent(() => contents.RawData(piece.Id))
                        )
                    ),
                _ => new NoSuch<Guid>(id)
            );

    private static IncompleteNewBlob<IBlob<TDetails>> IncompleteBlob(IBlob<TDetails> first) =>
        scopes =>
            scopes.Scope<IBlob<TDetails>>()
                .Match(scope => scope.CanRead(first), _ => true)
                    ? [first]
                    : [];

    private static InvalidOperationException ForbiddenReadException() =>
        new($"The incomplete blobs of {typeof(TDetails).Name} were read without an id. Read each one by its id.");
}
