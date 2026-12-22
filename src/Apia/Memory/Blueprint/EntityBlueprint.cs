using System.Linq.Expressions;
using Apia.Identity;
using Apia.Indexes;
using Apia.Kinds;
using Apia.Memory.Branch.Counts;
using Apia.Memory.Branch.Revisions;
using Apia.Memory.Store;

namespace Apia.Memory.Blueprint;

/// <summary>
/// A blueprint of one entity: <c>new EntityBlueprint&lt;Follow&gt;(follow => follow.FollowId, new
/// EntityIndexes&lt;Follow&gt;(follow => follow.FollowedId)).WithBlobs(contents)</c>.
/// </summary>
public sealed class EntityBlueprint<TEntity> : IBlueprint
{
    private readonly IIdentities identities;
    private readonly IIndexes indexes;
    private readonly IFeature feature;
    private readonly PresetKindValues<Func<IStore<TEntity>, ICountedReads, ICommitCounts, IStore<TEntity>>> imprints;

    /// <summary>An entity whose id the given member holds.</summary>
    public EntityBlueprint(Expression<Func<TEntity, Guid>> id, params IFeature[] features)
        : this(id, new EntityIndexes<TEntity>(), features)
    {
    }

    /// <summary>An entity whose id the given member holds, found by the indexes.</summary>
    public EntityBlueprint(Expression<Func<TEntity, Guid>> id, EntityIndexes<TEntity> indexes, params IFeature[] features)
        : this(
            new EntityIdentities<TEntity>(id),
            indexes,
            new JoinedFeature([new ConditionVerifyingFeature(), .. features])
        )
    {
    }

    /// <summary>An entity whose id the given identity derives.</summary>
    public EntityBlueprint(IIdentity<TEntity> identity, params IFeature[] features)
        : this(identity, new EntityIndexes<TEntity>(), features)
    {
    }

    /// <summary>An entity whose id the given identity derives, found by the indexes.</summary>
    public EntityBlueprint(IIdentity<TEntity> identity, EntityIndexes<TEntity> indexes, params IFeature[] features)
        : this(
            new IdentitiesWith<TEntity>(new EmptyIdentities(), identity),
            indexes,
            new JoinedFeature([new ConditionVerifyingFeature(), .. features])
        )
    {
    }

    /// <summary>The given blueprint of the entity, with the feature as well.</summary>
    public EntityBlueprint(EntityBlueprint<TEntity> blueprint, IFeature feature)
        : this(
            blueprint.identities,
            blueprint.indexes,
            new JoinedFeature(blueprint.feature, feature)
        )
    {
    }

    private EntityBlueprint(IIdentities identities, IIndexes indexes, IFeature feature)
    {
        this.identities = identities;
        this.indexes = indexes;
        this.feature = feature;
        imprints = new PresetKindValues<Func<IStore<TEntity>, ICountedReads, ICommitCounts, IStore<TEntity>>>(
            feature.Imprinted
        );
    }

    public IIdentities Identities() =>
        new JoinedIdentities(
            identities.With<Revision<TEntity>>(revision => revision.Id),
            feature.Identities<TEntity>()
        );

    public IIndexes Indexes() => indexes;

    public IMemory Imprinted(IMemory memory) => feature.Imprinted<TEntity>(identities, memory);

    public IStore<T> Imprinted<T>(IStore<T> store, ICountedReads reads, ICommitCounts counts) =>
        imprints.Value<Func<IStore<T>, ICountedReads, ICommitCounts, IStore<T>>, IIndexes>(
            indexes,
            static _ => static (other, _, _) => other
        )(store, reads, counts);
}
