using System.Linq.Expressions;
using Apia.Identity;
using Apia.Memory.Branch.Revisions;

namespace Apia.Memory.Blueprints;

/// <summary>
/// A blueprint of one entity: <c>new EntityBlueprint&lt;Poster&gt;(poster => poster.PosterId, new
/// BlobFeature(contents))</c>.
/// </summary>
public sealed class EntityBlueprint<T> : IBlueprint
{
    private readonly IIdentities identities;
    private readonly IReadOnlyCollection<IFeature> features;

    /// <summary>An entity whose id the given member holds.</summary>
    public EntityBlueprint(Expression<Func<T, Guid>> id, params IFeature[] features)
        : this(
            new EntityIdentities<T>(id),
            features
        )
    {
    }

    /// <summary>An entity whose id the given identity derives.</summary>
    public EntityBlueprint(IIdentity<T> identity, params IFeature[] features)
        : this(
            new IdentitiesWith<T>(new EmptyIdentities(), identity),
            features
        )
    {
    }

    private EntityBlueprint(IIdentities identities, IReadOnlyCollection<IFeature> features)
    {
        this.identities = identities;
        this.features = features;
    }

    public IIdentities Identities() =>
        new JoinedIdentities(
            features.Select(feature => feature.Identities<T>())
                .Prepend(
                    identities.With<Revision<T>>(revision => revision.Id)
                )
                .ToArray()
        );

    public IMemory Imprinted(IMemory memory) =>
        features.Aggregate(memory, (imprinted, feature) => feature.Imprinted<T>(identities, imprinted));
}
