using Apia.Memory.Blueprint;

namespace Apia.Memory.Blobs;

/// <summary>Extensions that add blobs to a blueprint.</summary>
public static class BlobFeatureSmarts
{
    /// <summary>Blueprint with blobs, raw data kept in the memory.</summary>
    // It answers an EntityBlueprint, so that the next one can follow.
#pragma warning disable STRICT1025
    public static EntityBlueprint<T> WithBlobs<T>(this EntityBlueprint<T> blueprint) =>
        new(
            blueprint,
            new BlobFeature()
        );
#pragma warning restore STRICT1025

    /// <summary>Blueprint with blobs, raw data kept in the contents.</summary>
    // It answers an EntityBlueprint, so that the next one can follow.
#pragma warning disable STRICT1025
    public static EntityBlueprint<T> WithBlobs<T>(this EntityBlueprint<T> blueprint, IContents contents) =>
        new(
            blueprint,
            new BlobFeature(contents)
        );
#pragma warning restore STRICT1025
}
