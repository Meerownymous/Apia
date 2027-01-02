using Apia.Memory.Blobs;
using Apia.Memory.Blueprint;
using Apia.Tests.Entities;

namespace Apia.Tests.Identity;

/// <summary>Blueprint of the example entities, with features for blobs and posts.</summary>
// Note is missing here on purpose. Album has no feature for blobs, so that a test can decorate its memory with one.
public sealed class ExampleBlueprint(IFeature blobs, IFeature[] postFeatures) : BlueprintEnvelope(
    new EntityBlueprint<User>(new UserIdentity()),
    new EntityBlueprint<Post>(new PostIdentity(), postFeatures),
    new EntityBlueprint<Comment>(new CommentIdentity()),
    new EntityBlueprint<Measurement>(new MeasurementIdentity()),
    new EntityBlueprint<Concert>(new ConcertIdentity()),
    new EntityBlueprint<Album>(new AlbumIdentity()),
    new EntityBlueprint<BlobLocation<Album>>(location => location.Id),
    new EntityBlueprint<BlobPiece<Album>>(piece => piece.Id),
    new EntityBlueprint<Seat>(new SeatIdentity()),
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
    /// <summary>Blueprint that keeps raw data in the contents of the memory.</summary>
    public ExampleBlueprint() : this(new BlobFeature(), []) { }
}
