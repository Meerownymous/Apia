using Apia.Identity;

namespace Apia.Memory.Blueprints;

/// <summary>A feature that answers as the one given.</summary>
public abstract class FeatureEnvelope(IFeature inner) : IFeature
{
    public IIdentities Identities<T>() => inner.Identities<T>();

    public IMemory Imprinted<T>(IIdentities identities, IMemory memory) =>
        inner.Imprinted<T>(identities, memory);
}
