using Apia.Memory.Branch.Questions;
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
                : throw Replaced(id),
            _ => throw Replaced(id)
        );
    }

    /// <summary>The fingerprint of the given details, the same for every details showing the same values.</summary>
    private static Guid Fingerprint(TDetails details) =>
        new ShownValuesIdentity<TDetails>()
            .Of(details);

    /// <summary>The refusal of raw data whose blob a later commit replaced or deleted.</summary>
    private static InvalidOperationException Replaced(Guid id) =>
        new(
            $"The blob {id} was replaced or deleted by a commit since it was read. Read the blob again."
        );
}
