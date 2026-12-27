using Apia.Memory.Blueprint;

namespace Apia.Memory.Blobs;

/// <summary>Blueprint with blobs.</summary>
public sealed class WithBlobsBlueprint<TEntity> : EntityBlueprint<TEntity>
{
    /// <summary>Raw data kept in the memory.</summary>
    public WithBlobsBlueprint(EntityBlueprint<TEntity> blueprint) : base(blueprint, new BlobFeature()) { }

    /// <summary>Raw data kept in the contents.</summary>
    public WithBlobsBlueprint(EntityBlueprint<TEntity> blueprint, IContents contents)
        : base(blueprint, new BlobFeature(contents))
    {
    }
}
