using Apia.Identity;
using Apia.Memory;

namespace Apia.Composition;

/// <summary>Blueprints that answer as the ones given.</summary>
public abstract class BlueprintsEnvelope(IBlueprints inner) : IBlueprints
{
    /// <summary>The given blueprints as one.</summary>
    public BlueprintsEnvelope(params IBlueprints[] inner)
        : this(
            new JoinedBlueprints(inner)
        )
    {
    }

    public IIdentities Identities() => inner.Identities();

    public IMemory Memory(IMemory plain) => inner.Memory(plain);
}
