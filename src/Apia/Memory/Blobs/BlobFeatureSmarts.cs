using Apia.Memory.Blueprint;

namespace Apia.Memory.Blobs;

/// <summary>Extensions that give the blueprint of an entity the feature of blobs.</summary>
public static class BlobFeatureSmarts
{
    /// <summary>The given blueprint of an entity with blobs beside it, their raw data kept where the memory keeps it.</summary>
    public static EntityBlueprint<T> WithBlobs<T>(this EntityBlueprint<T> blueprint) =>
        new(
            blueprint,
            new BlobFeature()
        );

    /// <summary>The given blueprint of an entity with blobs beside it, their raw data kept in the contents.</summary>
    public static EntityBlueprint<T> WithBlobs<T>(this EntityBlueprint<T> blueprint, IContents contents) =>
        new(
            blueprint,
            new BlobFeature(contents)
        );
}
