using Apia.Identity;
using Apia.Indexes;
using Apia.Memory.Blobs;
using Apia.Query;

namespace Apia.Memory.Blueprint;

/// <summary>Memory of a blueprint, with its features and the given warps.</summary>
// It refuses a text that not every backend can store.
public sealed class ImprintedMemory(
    IWarps recallWarps,
    IWarps branchWarps,
    IContents contents,
    Func<IIdentities, IIndexes, IMemory> memory,
    IBlueprint blueprint
)
    : MemoryEnvelope(() =>
        new WarpedMemory(
            recallWarps,
            branchWarps,
            blueprint.Imprinted(
                new TextVerifyingMemory(
                    memory(
                        new RememberingIdentities(
                            blueprint.Identities()
                        ),
                        blueprint.Indexes()
                    )
                ),
                contents
            )
        )
    )
{
    /// <summary>Memory of several blueprints together.</summary>
    public ImprintedMemory(
        IWarps warps, IContents contents, Func<IIdentities, IIndexes, IMemory> memory, params IBlueprint[] blueprints
    )
        : this(
            warps,
            warps,
            contents,
            memory,
            new JoinedBlueprint(blueprints)
        )
    {
    }
}
