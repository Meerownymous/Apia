using System.Linq.Expressions;
using Apia.Identity;
using Apia.Memory;
using Apia.Query;

namespace Apia.Composition;

/// <summary>
/// One entity type of a memory, its id and the features it has:
/// <c>new Blueprint&lt;Poster&gt;(poster => poster.PosterId, new BlobFeature(contents))</c>.
/// </summary>
public sealed class Blueprint<T> : IBlueprints
{
    private readonly IIdentities own;
    private readonly IReadOnlyCollection<IFeature> features;

    /// <summary>The type whose id the given member holds, which every backend, Postgres included, takes from here.</summary>
    public Blueprint(Expression<Func<T, Guid>> id, params IFeature[] features)
        : this(
            new IdentityFor<T>(id),
            features
        )
    {
    }

    /// <summary>The type whose id the given identity derives.</summary>
    public Blueprint(IIdentity<T> identity, params IFeature[] features)
        : this(
            new IdentitiesWith<T>(new EmptyIdentities(), identity),
            features
        )
    {
    }

    private Blueprint(IIdentities own, IReadOnlyCollection<IFeature> features)
    {
        this.own = own;
        this.features = features;
    }

    public IIdentities Identities() =>
        features.Aggregate(own, (known, feature) => feature.Identities<T>(known));

    public IMemory Memory(IWarps warps, IMemory inner) =>
        features.Aggregate(inner, (memory, feature) => feature.Memory<T>(own, warps, memory));
}
