using Apia.Identity;
using Apia.Indexes;

namespace Apia.Memory.Blueprint;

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

    public IIndexes Indexes() => inner.Indexes();

    public IMemory Imprinted(IMemory memory) => inner.Imprinted(memory);
}
