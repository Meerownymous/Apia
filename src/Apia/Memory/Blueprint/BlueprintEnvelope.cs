using Apia.Identity;

namespace Apia.Memory.Blueprint;

/// <summary>A blueprint that answers as the given functions do.</summary>
public abstract class BlueprintEnvelope(Func<IIdentities> identities, Func<IMemory, IMemory> memoryAsImprintedMemory) : IBlueprint
{
    /// <summary>A blueprint that answers as the one given.</summary>
    public BlueprintEnvelope(IBlueprint inner) : this(inner.Identities, inner.Imprinted) { }

    /// <summary>The given blueprints as one.</summary>
    public BlueprintEnvelope(params IBlueprint[] inner)
        : this(
            new JoinedBlueprint(inner)
        )
    {
    }

    public IIdentities Identities() => identities();

    public IMemory Imprinted(IMemory memory) => memoryAsImprintedMemory(memory);
}
