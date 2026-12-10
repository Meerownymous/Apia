using System.Linq.Expressions;
using Apia.Identity;
using Apia.Memory;
using Apia.Memory.Branch.Revisions;

namespace Apia.Composition;

/// <summary>
/// A blueprint of one entity type: <c>new EntityBlueprint&lt;Poster&gt;(poster => poster.PosterId, new
/// BlobFeature(contents))</c>.
/// </summary>
public sealed class EntityBlueprint<T> : IBlueprint
{
    private readonly IIdentities own;
    private readonly IReadOnlyCollection<IFeature> features;

    /// <summary>The type whose id the given member holds.</summary>
    public EntityBlueprint(Expression<Func<T, Guid>> id, params IFeature[] features)
        : this(
            new EntityIdentities<T>(id),
            features
        )
    {
    }

    /// <summary>The type whose id the given identity derives.</summary>
    public EntityBlueprint(IIdentity<T> identity, params IFeature[] features)
        : this(
            new IdentitiesWith<T>(new EmptyIdentities(), identity),
            features
        )
    {
    }

    private EntityBlueprint(IIdentities own, IReadOnlyCollection<IFeature> features)
    {
        this.own = own;
        this.features = features;
    }

    public IIdentities Identities() =>
        features.Aggregate(
            own.With<Revision<T>>(revision => revision.Id),
            (known, feature) => feature.Identities<T>(known)
        );

    public IMemory Memory(IMemory inner) =>
        features.Aggregate(inner, (memory, feature) => feature.Memory<T>(own, memory));
}
