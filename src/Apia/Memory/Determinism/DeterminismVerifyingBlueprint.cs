using Apia.Memory.Blueprint;

namespace Apia.Memory.Determinism;

/// <summary>The given blueprint, imprinting a memory that asks each query twice and throws where the two answers differ.</summary>
public sealed class DeterminismVerifyingBlueprint(IBlueprint inner)
    : BlueprintEnvelope(
        inner.Identities,
        memory =>
            new DeterminismVerifyingMemory(
                inner.Imprinted(memory)
            )
    )
{
    /// <summary>The given blueprints as one, imprinting a memory that asks each query twice.</summary>
    public DeterminismVerifyingBlueprint(params IBlueprint[] blueprints)
        : this(
            new JoinedBlueprint(blueprints)
        )
    {
    }
}
