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
            opened = await Opened(
                id,
                details,
                contents,
                await location()
            );
        }
        catch (InvalidOperationException)
        {
            // A commit may have given the blob new raw data under the same details, so its location is read again.
            opened = await Opened(
                id,
                details,
                contents,
                await locations.Entity(id)
            );
        }
        return opened;
    })
{
    /// <summary>Raw data at the location, refused if it was saved with other details.</summary>
    private static Task<Stream> Opened(
        Guid id, TDetails details, IContents contents, OneOf<BlobLocation<TDetails>, NotFound> located
    ) =>
        located.Match(
            // A location with other details belongs to a blob that was committed after these details were read.
            location => location.DetailsFingerprint == Fingerprint(details)
                ? contents.Stream(location.Location)
                : throw Outdated(id),
            _ => throw Outdated(id)
        );

    /// <summary>Fingerprint of the details.</summary>
    private static Guid Fingerprint(TDetails details) =>
        new JsonIdentity<TDetails>()
            .Of(details);

    /// <summary>Exception for a blob replaced or deleted since it was read.</summary>
    private static InvalidOperationException Outdated(Guid id) =>
        new(
            $"The blob {id} was replaced or deleted by a commit since it was read. Read the blob again."
        );
}
