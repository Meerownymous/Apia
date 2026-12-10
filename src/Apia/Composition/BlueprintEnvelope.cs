using Apia.Identity;
using Apia.Memory;

namespace Apia.Composition;

/// <summary>A blueprint that answers as the one given.</summary>
public abstract class BlueprintEnvelope(IBlueprint inner) : IBlueprint
{
    /// <summary>The given blueprints as one.</summary>
    public BlueprintEnvelope(params IBlueprint[] inner)
        : this(
            new JoinedBlueprint(inner)
        )
    {
    }

    public IIdentities Identities() => inner.Identities();

    public IMemory Memory(IMemory plain) => inner.Memory(plain);
}
