using Apia.Identity;
using Apia.Memory.Entities;
using Apia.Memory.Store;
using OneOf;

namespace Apia.Memory.Blobs;

/// <summary>
/// The raw data of the blob with the given id and details, under the location the given function answers with, and
/// where no raw data lies there, under the location the given locations keep for it when it is opened; a location saved
/// with other details, or none, throws InvalidOperationException.
/// </summary>
public sealed class LocatedContent<TDetails>(
    Guid id,
    TDetails details,
    Func<Task<OneOf<BlobLocation<TDetails>, NotFound>>> location,
    IEntities<BlobLocation<TDetails>> locations,
    IContents contents
)
    : IContent
{
    public async Task<Stream> Stream()
    {
        Stream opened;
        try
        {
            opened = await Opened(
                await location()
            );
        }
        catch (InvalidOperationException)
        {
            // A commit since the location was read may have replaced the raw data alone, which the stored location names.
            opened = await Opened(
                await locations.Entity(id)
            );
        }
        return opened;
    }

    /// <summary>The raw data under the given location, where it was saved with these details.</summary>
    // A location saved with other details belongs to a blob committed after these details were read.
    private Task<Stream> Opened(OneOf<BlobLocation<TDetails>, NotFound> located) =>
        located.Match(
            location => location.DetailsFingerprint == Fingerprint(details)
                ? contents.Stream(location.Location)
                : throw Outdated(id),
            _ => throw Outdated(id)
        );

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
