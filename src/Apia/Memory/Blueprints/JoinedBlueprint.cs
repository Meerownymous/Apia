using Apia.Identity;

namespace Apia.Memory.Blueprints;

/// <summary>The given blueprints as one, the later one holding for an entity two of them identify.</summary>
public sealed class JoinedBlueprint(params IBlueprint[] given) : IBlueprint
{
    public IIdentities Identities() =>
        new JoinedIdentities(
            given.Select(each => each.Identities())
                .ToArray()
        );

    public IMemory Memory(IMemory inner) =>
        given.Aggregate(inner, (memory, each) => each.Memory(memory));
}
