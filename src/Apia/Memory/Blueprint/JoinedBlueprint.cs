using Apia.Identity;
using Apia.Indexes;

namespace Apia.Memory.Blueprint;

/// <summary>The given blueprints as one, the later one holding for an entity two of them identify.</summary>
public sealed class JoinedBlueprint(params IBlueprint[] given) : IBlueprint
{
    public IIdentities Identities() =>
        new JoinedIdentities(
            given.Select(each => each.Identities())
                .ToArray()
        );

    public IIndexes Indexes() =>
        new JoinedIndexes(
            given.Select(each => each.Indexes())
                .ToArray()
        );

    public IMemory Imprinted(IMemory memory) =>
        given.Aggregate(memory, (imprinted, each) => each.Imprinted(imprinted));
}
