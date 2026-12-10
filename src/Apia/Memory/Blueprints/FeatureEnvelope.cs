using Apia.Identity;

namespace Apia.Memory.Blueprints;

/// <summary>A feature that answers as the one given.</summary>
public abstract class FeatureEnvelope(IFeature feature) : IFeature
{
    public IIdentities Extended<T>(IIdentities identities) => feature.Extended<T>(identities);

    public IMemory Imprinted<T>(IIdentities identities, IMemory memory) =>
        feature.Imprinted<T>(identities, memory);
}
