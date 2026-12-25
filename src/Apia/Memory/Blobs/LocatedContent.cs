using Apia.Identity;
using Apia.Memory.Entities;
using Apia.Memory.Store;
using OneOf;

namespace Apia.Memory.Blobs;

/// <summary>The raw data of a blob, read from the location stored for it.</summary>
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
    /// <summary>The raw data at the location, refused if the location was saved with other details.</summary>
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

    /// <summary>The fingerprint of the details, the same for details with equal values.</summary>
    private static Guid Fingerprint(TDetails details) =>
        new JsonIdentity<TDetails>()
            .Of(details);

    /// <summary>The exception for a blob that was replaced or deleted since it was read.</summary>
    private static InvalidOperationException Outdated(Guid id) =>
        new(
            $"The blob {id} was replaced or deleted by a commit since it was read. Read the blob again."
        );
}
