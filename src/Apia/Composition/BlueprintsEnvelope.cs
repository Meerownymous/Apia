using Apia.Identity;
using Apia.Memory;

namespace Apia.Composition;

/// <summary>Blueprints that answer as the ones given.</summary>
public abstract class BlueprintsEnvelope : IBlueprints
{
    private readonly IBlueprints inner;

    /// <summary>The blueprints that answer as the ones given.</summary>
    public BlueprintsEnvelope(IBlueprints inner) => this.inner = inner;

    /// <summary>The blueprints that answer as the ones given together.</summary>
    public BlueprintsEnvelope(params IBlueprints[] inner)
        : this(
            new JoinedBlueprints(inner)
        )
    {
    }

    public IIdentities Identities() => inner.Identities();

    public IMemory Memory(IMemory plain) => inner.Memory(plain);
}
