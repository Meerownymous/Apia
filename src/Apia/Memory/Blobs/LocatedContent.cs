using Apia.Identity;
using Apia.Memory.Entities;
using Apia.Memory.Store;
using OneOf;

namespace Apia.Memory.Blobs;

/// <summary>Raw data of a blob, read from its stored location.</summary>
/// <remarks>A blob that was replaced or deleted since it was read throws InvalidOperationException.</remarks>
public sealed class LocatedContent<TDetails>(
    Guid id,
    TDetails details,
    Func<Task<OneOf<BlobLocation<TDetails>, NotFound>>> location,
    IEntities<BlobLocation<TDetails>> locations,
    IContents contents
)
    : ContentEnvelope(async () =>
    {
        Stream opened;
        try
        {
            var located = await location();
            opened = await RawDataOrThrow(id, details, contents, located);
        }
        catch (InvalidOperationException)
        {
            var located = await locations.Entity(id);
            opened = await RawDataOrThrow(id, details, contents, located);
        }
        return opened;
    })
{
    private static Task<Stream> RawDataOrThrow(
        Guid id, TDetails details, IContents contents, OneOf<BlobLocation<TDetails>, NotFound> located
    ) =>
        located.Match(
            location => location.DetailsFingerprint == Fingerprint(details)
                ? Opened(contents, location.Pieces)
                : throw OutdatedBlobException(id),
            _ => throw OutdatedBlobException(id)
        );

    private static Task<Stream> Opened(IContents contents, IReadOnlyList<LocatedPiece> pieces) =>
        pieces.Count == 1
            ? contents.RawData(
                pieces[0].Location
            )
            : new JoinedContent(contents, pieces)
                .RawData();

    private static Guid Fingerprint(TDetails details) =>
        new JsonIdentity<TDetails>()
            .Of(details);

    private static InvalidOperationException OutdatedBlobException(Guid id) =>
        new($"The blob {id} was replaced or deleted by a commit since it was read. Read the blob again.");
}
