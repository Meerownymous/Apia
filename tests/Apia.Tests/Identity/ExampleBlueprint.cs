using Apia.Memory.Blobs;
using Apia.Memory.Blueprints;
using Apia.Ram;
using Apia.Tests.Entities;

namespace Apia.Tests.Identity;

/// <summary>The example entity types, the raw data of posters and scans in the given contents; Note is left out on purpose.</summary>
public sealed class ExampleBlueprint(IContents contents) : BlueprintEnvelope(
    new EntityBlueprint<User>(new UserIdentity()),
    new EntityBlueprint<Post>(new PostIdentity()),
    new EntityBlueprint<Comment>(new CommentIdentity()),
    new EntityBlueprint<Measurement>(new MeasurementIdentity()),
    new EntityBlueprint<Concert>(new ConcertIdentity()),
    new EntityBlueprint<Poster>(
        poster => poster.PosterId,
        new BlobFeature(contents)
    ),
    new EntityBlueprint<Scan>(
        scan => scan.ScanId,
        new BlobFeature(contents)
    )
)
{
    /// <summary>The example entity types, raw data in the process.</summary>
    public ExampleBlueprint() : this(new RamContents()) { }
}
