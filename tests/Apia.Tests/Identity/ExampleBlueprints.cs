using Apia.Blobs;
using Apia.Composition;
using Apia.Ram;
using Apia.Tests.Entities;

namespace Apia.Tests.Identity;

/// <summary>
/// The example entity types, shared by every backend, the raw data of posters and scans in the given contents; Note
/// is left out on purpose.
/// </summary>
public sealed class ExampleBlueprints(IContents contents) : BlueprintsEnvelope(
    new Blueprint<User>(new UserIdentity()),
    new Blueprint<Post>(new PostIdentity()),
    new Blueprint<Comment>(new CommentIdentity()),
    new Blueprint<Measurement>(new MeasurementIdentity()),
    new Blueprint<Concert>(new ConcertIdentity()),
    new Blueprint<Poster>(
        poster => poster.PosterId,
        new BlobFeature(contents)
    ),
    new Blueprint<Scan>(
        scan => scan.ScanId,
        new BlobFeature(contents)
    )
)
{
    /// <summary>The example entity types, raw data in the process.</summary>
    public ExampleBlueprints() : this(new RamContents()) { }
}
