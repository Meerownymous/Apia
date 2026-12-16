using System.Linq.Expressions;
using Apia.Identity;
using Apia.Indexes;
using Apia.Memory.Branch.Revisions;

namespace Apia.Memory.Blueprint;

/// <summary>
/// A blueprint of one entity: <c>new EntityBlueprint&lt;Follow&gt;(follow => follow.FollowId, new
/// EntityIndexes&lt;Follow&gt;(follow => follow.FollowedId), new BlobFeature(contents))</c>.
/// </summary>
public sealed class EntityBlueprint<T> : BlueprintEnvelope
{
    /// <summary>An entity whose id the given member holds.</summary>
    public EntityBlueprint(Expression<Func<T, Guid>> id, params IFeature[] features)
        : this(id, new EntityIndexes<T>(), features)
    {
    }

    /// <summary>An entity whose id the given member holds, found by the indexes.</summary>
    public EntityBlueprint(Expression<Func<T, Guid>> id, EntityIndexes<T> indexes, params IFeature[] features)
        : this(
            new EntityIdentities<T>(id),
            indexes,
            features
        )
    {
    }

    /// <summary>An entity whose id the given identity derives.</summary>
    public EntityBlueprint(IIdentity<T> identity, params IFeature[] features)
        : this(identity, new EntityIndexes<T>(), features)
    {
    }

    /// <summary>An entity whose id the given identity derives, found by the indexes.</summary>
    public EntityBlueprint(IIdentity<T> identity, EntityIndexes<T> indexes, params IFeature[] features)
        : this(
            new IdentitiesWith<T>(new EmptyIdentities(), identity),
            indexes,
            features
        )
    {
    }

    private EntityBlueprint(IIdentities identities, IIndexes indexes, IReadOnlyCollection<IFeature> features)
        : base(
            () =>
                new JoinedIdentities(
                    features.Select(feature => feature.Identities<T>())
                        .Prepend(
                            identities.With<Revision<T>>(revision => revision.Id)
                        ).ToArray()
                ),
            () => indexes,
            memory =>
                features.Aggregate(memory, (imprinted, feature) => feature.Imprinted<T>(identities, imprinted)),
            (stores, counts) =>
                features.Aggregate(stores, (decorated, feature) => feature.Decorated<T>(decorated, counts))
        )
    {
    }
}
