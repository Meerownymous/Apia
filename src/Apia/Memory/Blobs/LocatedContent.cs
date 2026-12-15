using Apia.Identity;
using Apia.Memory.Entities;

namespace Apia.Memory.Blobs;

/// <summary>
/// The raw data of the blob with the given id and details, under the location the given locations keep for it at the
/// moment it is opened; a location saved with other details throws InvalidOperationException.
/// </summary>
public sealed class LocatedContent<TDetails>(
    Guid id,
    TDetails details,
    IEntities<BlobLocation<TDetails>> locations,
    IContents contents
)
    : IContent
{
    public async Task<Stream> Stream()
    {
        var located = await locations.Entity(id);
        // A location saved with other details belongs to a blob committed after these details were read.
        return await located.Match(
            location => location.DetailsFingerprint == Fingerprint(details)
                ? contents.Stream(location.Location)
                : throw Outdated(id),
            _ => throw Outdated(id)
        );
    }

    /// <summary>The fingerprint of the given details, the same for all details whose members hold equal values.</summary>
    private static Guid Fingerprint(TDetails details) =>
        new JsonIdentity<TDetails>()
            .Of(details);

    /// <summary>The refusal of raw data that belongs to other details than the blob with the given id holds.</summary>
    private static InvalidOperationException Outdated(Guid id) =>
        new(
            $"The blob {id} was replaced or deleted by a commit since it was read. Read the blob again."
        );
}
