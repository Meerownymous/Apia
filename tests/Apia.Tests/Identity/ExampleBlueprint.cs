using Apia.Memory.Blobs;
using Apia.Memory.Blueprint;
using Apia.Tests.Entities;

namespace Apia.Tests.Identity;

/// <summary>The blueprint of the example entities other than Note, with features for its blobs and for its posts.</summary>
public sealed class ExampleBlueprint(IFeature blobs, IFeature[] postFeatures) : BlueprintEnvelope(
    new EntityBlueprint<User>(new UserIdentity()),
    new EntityBlueprint<Post>(new PostIdentity(), postFeatures),
    new EntityBlueprint<Comment>(new CommentIdentity()),
    new EntityBlueprint<Measurement>(new MeasurementIdentity()),
    new EntityBlueprint<Concert>(new ConcertIdentity()),
    new EntityBlueprint<Album>(new AlbumIdentity()),
    new EntityBlueprint<Poster>(
        poster => poster.PosterId,
        blobs
    ),
    new EntityBlueprint<Scan>(
        scan => scan.ScanId,
        blobs
    ),
    new EntityBlueprint<Recording>(
        recording => recording.RecordingId,
        blobs
    )
)
{
    /// <summary>The blueprint of the example entities, with raw data in the given contents.</summary>
    public ExampleBlueprint(IContents contents) : this(new BlobFeature(contents), []) { }

    /// <summary>The blueprint of the example entities, with raw data in the contents of its memory.</summary>
    public ExampleBlueprint() : this(new BlobFeature(), []) { }
}
