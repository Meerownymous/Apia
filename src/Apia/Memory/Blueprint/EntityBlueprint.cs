using System.Linq.Expressions;
using Apia.Identity;
using Apia.Indexes;
using Apia.Sources;
using Apia.Memory.Blobs;
using Apia.Memory.Branch.Counts;
using Apia.Memory.Branch.Revisions;
using Apia.Memory.Store;

namespace Apia.Memory.Blueprint;

/// <summary>
/// Blueprint of one entity: <c>new EntityBlueprint&lt;Follow&gt;(follow => follow.FollowId, new
/// EntityIndexes&lt;Follow&gt;(follow => follow.FollowedId)).WithBlobs()</c>.
/// </summary>
public sealed class EntityBlueprint<TEntity> : IBlueprint
{
    private readonly IIdentities identities;
    private readonly IIndexes indexes;
    private readonly IFeature feature;
    private readonly PresetObjectSource<Func<IStore<TEntity>, ICountedReads, ICommitCounts, IStore<TEntity>>> imprints;

    /// <summary>The id is the given member.</summary>
    public EntityBlueprint(Expression<Func<TEntity, Guid>> id, params IFeature[] features)
        : this(id, new EntityIndexes<TEntity>(), features)
    {
    }

    /// <summary>The id is the given member, and the entity has indexes.</summary>
    public EntityBlueprint(Expression<Func<TEntity, Guid>> id, EntityIndexes<TEntity> indexes, params IFeature[] features)
        : this(
            new EntityIdentities<TEntity>(id),
            indexes,
            new JoinedFeature([new ConditionVerifyingFeature(), .. features])
        )
    {
    }

    /// <summary>The id comes from the given identity.</summary>
    public EntityBlueprint(IIdentity<TEntity> identity, params IFeature[] features)
        : this(identity, new EntityIndexes<TEntity>(), features)
    {
    }

    /// <summary>The id comes from the given identity, and the entity has indexes.</summary>
    public EntityBlueprint(IIdentity<TEntity> identity, EntityIndexes<TEntity> indexes, params IFeature[] features)
        : this(
            new EntityIdentities<TEntity>(identity),
            indexes,
            new JoinedFeature([new ConditionVerifyingFeature(), .. features])
        )
    {
    }

    /// <summary>Blueprint with one more feature.</summary>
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
        imprints = new PresetObjectSource<Func<IStore<TEntity>, ICountedReads, ICommitCounts, IStore<TEntity>>>(feature.Imprinted);
    }

    public IIdentities Identities() =>
        new JoinedIdentities(
            identities,
            new EntityIdentities<Revision<TEntity>>(revision => revision.Id),
            feature.Identities<TEntity>()
        );

    public IIndexes Indexes() =>
        new JoinedIndexes(
            indexes,
            feature.Indexes<TEntity>()
        );

    public IMemory Imprinted(IMemory memory, IContents contents) =>
        feature.Imprinted<TEntity>(identities, memory, contents);

    public IStore<T> Imprinted<T>(IStore<T> store, ICountedReads reads, ICommitCounts counts) =>
        imprints.Object<Func<IStore<T>, ICountedReads, ICommitCounts, IStore<T>>>()
            .Match(imprint => imprint(store, reads, counts), _ => store);
}
