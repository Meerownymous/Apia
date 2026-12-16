using Apia.Memory.Blobs;
using Apia.Memory.Blueprint;
using Apia.Ram;
using Apia.Tests.Entities;

namespace Apia.Tests.Identity;

/// <summary>The blueprint of the example entities, posts with the given features, and Note left out on purpose.</summary>
public sealed class ExampleBlueprint(IContents contents, IFeature[] postFeatures) : BlueprintEnvelope(
    new EntityBlueprint<User>(new UserIdentity()),
    new EntityBlueprint<Post>(new PostIdentity(), postFeatures),
    new EntityBlueprint<Comment>(new CommentIdentity()),
    new EntityBlueprint<Measurement>(new MeasurementIdentity()),
    new EntityBlueprint<Concert>(new ConcertIdentity()),
    new EntityBlueprint<Album>(new AlbumIdentity()),
    new EntityBlueprint<Poster>(
        poster => poster.PosterId,
        new BlobFeature(contents)
    ),
    new EntityBlueprint<Scan>(
        scan => scan.ScanId,
        new BlobFeature(contents)
    ),
    new EntityBlueprint<Recording>(
        recording => recording.RecordingId,
        new BlobFeature(contents)
    )
)
{
    /// <summary>The blueprint of the example entities, with raw data in the given contents.</summary>
    public ExampleBlueprint(IContents contents) : this(contents, []) { }

    /// <summary>The blueprint of the example entities, with raw data in the process.</summary>
    public ExampleBlueprint() : this(new RamContents()) { }
}
