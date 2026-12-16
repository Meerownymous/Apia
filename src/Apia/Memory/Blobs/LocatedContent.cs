using Apia.Identity;
using Apia.Memory.Entities;
using Apia.Memory.Store;
using OneOf;

namespace Apia.Memory.Blobs;

/// <summary>The raw data of the blob with the given id and details, under the location kept for it.</summary>
/// <remarks>A location saved with other details, or none, throws InvalidOperationException.</remarks>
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
            // A commit since the location was read may have replaced the raw data alone, which the stored location names.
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
    /// <summary>The raw data under the given location, where it was saved with these details.</summary>
    // A location saved with other details belongs to a blob committed after these details were read.
    private static Task<Stream> Opened(
        Guid id, TDetails details, IContents contents, OneOf<BlobLocation<TDetails>, NotFound> located
    ) =>
        located.Match(
            location => location.DetailsFingerprint == Fingerprint(details)
                ? contents.Stream(location.Location)
                : throw Outdated(id),
            _ => throw Outdated(id)
        );

    /// <summary>The fingerprint of the given details, the same for all details with equal values.</summary>
    private static Guid Fingerprint(TDetails details) =>
        new JsonIdentity<TDetails>()
            .Of(details);

    /// <summary>The refusal of raw data that belongs to other details than the blob with the given id holds.</summary>
    private static InvalidOperationException Outdated(Guid id) =>
        new(
            $"The blob {id} was replaced or deleted by a commit since it was read. Read the blob again."
        );
}
