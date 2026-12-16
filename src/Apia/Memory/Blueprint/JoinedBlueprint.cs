using Apia.Identity;
using Apia.Indexes;

namespace Apia.Memory.Blueprint;

/// <summary>The given blueprints as one; where two identify an entity, the later one holds.</summary>
public sealed class JoinedBlueprint(params IBlueprint[] given)
    : BlueprintEnvelope(
        () =>
            new JoinedIdentities(
                given.Select(each => each.Identities())
                    .ToArray()
            ),
        () =>
            new JoinedIndexes(
                given.Select(each => each.Indexes())
                    .ToArray()
            ),
        memory => given.Aggregate(memory, (imprinted, each) => each.Imprinted(imprinted)),
        (stores, counts) => given.Aggregate(stores, (imprintedStores, each) => each.Imprinted(imprintedStores, counts))
    );
