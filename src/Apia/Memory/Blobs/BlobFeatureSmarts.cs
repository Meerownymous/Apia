using Apia.Memory.Blueprint;

namespace Apia.Memory.Blobs;

/// <summary>Extensions that add blobs to a blueprint.</summary>
public static class BlobFeatureSmarts
{
    /// <summary>Blueprint with blobs whose raw data is kept in the memory.</summary>
    // It returns an EntityBlueprint, so that another call can follow.
#pragma warning disable SNIP1025_InstantiatingSmart
    public static EntityBlueprint<T> WithBlobs<T>(this EntityBlueprint<T> blueprint) =>
        new(
            blueprint,
            new BlobFeature()
        );
#pragma warning restore SNIP1025_InstantiatingSmart

    /// <summary>Blueprint with blobs whose raw data is kept in the given contents.</summary>
    // It returns an EntityBlueprint, so that another call can follow.
#pragma warning disable SNIP1025_InstantiatingSmart
    public static EntityBlueprint<T> WithBlobs<T>(this EntityBlueprint<T> blueprint, IContents contents) =>
        new(
            blueprint,
            new BlobFeature(contents)
        );
#pragma warning restore SNIP1025_InstantiatingSmart
}
