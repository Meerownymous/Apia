using System.Linq.Expressions;
using Apia.Identity;
using Apia.Indexes;
using Apia.Memory.Branch.Counts;
using Apia.Memory.Branch.Revisions;
using Apia.Memory.Store;

namespace Apia.Memory.Blueprint;

/// <summary>
/// A blueprint of one entity: <c>new EntityBlueprint&lt;Follow&gt;(follow => follow.FollowId, new
/// EntityIndexes&lt;Follow&gt;(follow => follow.FollowedId)).WithBlobs(contents)</c>.
/// </summary>
public sealed class EntityBlueprint<T> : BlueprintEnvelope
{
    private readonly IIdentities identities;
    private readonly IIndexes indexes;
    private readonly IReadOnlyCollection<IFeature> features;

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

    /// <summary>The given blueprint of the entity, with the feature as well.</summary>
    public EntityBlueprint(EntityBlueprint<T> blueprint, IFeature feature)
        : this(
            blueprint.identities,
            blueprint.indexes,
            [.. blueprint.features, feature]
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
            (stores, reads) =>
                ImprintedStores(
                    features.ToArray(),
                    stores,
                    reads
                ),
            () =>
                features.SelectMany(feature => feature.CountedEntities<T>())
                    .Distinct()
                    .ToList()
        )
    {
        this.identities = identities;
        this.indexes = indexes;
        this.features = features;
    }

    /// <summary>The stores imprinted with the features, each one reading through the stores as those ahead imprint them.</summary>
    private static IStores ImprintedStores(IFeature[] features, IStores stores, ICountedReads reads) =>
        features.Length == 0
            ? stores
            : features[^1]
                .Imprinted<T>(
                    ImprintedStores(features[..^1], stores, reads),
                    new ImprintedCountedReads(
                        reads,
                        readStores => ImprintedStores(features[..^1], readStores, reads)
                    )
                );
}
