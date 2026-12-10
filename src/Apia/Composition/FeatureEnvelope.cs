using Apia.Identity;
using Apia.Memory;

namespace Apia.Composition;

/// <summary>A feature that answers as the one given.</summary>
public abstract class FeatureEnvelope : IFeature
{
    private readonly IFeature feature;

    /// <summary>The feature that answers as the one given.</summary>
    public FeatureEnvelope(IFeature feature) => this.feature = feature;

    public IIdentities Identities<T>(IIdentities inner) => feature.Identities<T>(inner);

    public IMemory Memory<T>(IIdentities identities, IMemory inner) =>
        feature.Memory<T>(identities, inner);
}
