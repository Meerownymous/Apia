using Apia.Memory.Blueprint;

namespace Apia.Memory.Blobs;

/// <summary>Extensions that add blobs to a blueprint.</summary>
public static class BlobFeatureSmarts
{
    /// <summary>Blueprint with blobs, raw data kept in the memory.</summary>
    public static EntityBlueprint<T> WithBlobs<T>(this EntityBlueprint<T> blueprint) =>
        new(
            blueprint,
            new BlobFeature()
        );

    /// <summary>Blueprint with blobs, raw data kept in the contents.</summary>
    public static EntityBlueprint<T> WithBlobs<T>(this EntityBlueprint<T> blueprint, IContents contents) =>
        new(
            blueprint,
            new BlobFeature(contents)
        );
}
