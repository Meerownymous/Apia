using Apia.Identity;
using Apia.Indexes;
using Apia.Memory.Branch.Counts;
using Apia.Memory.Store;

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
        (stores, reads) => ImprintedStores(given, stores, reads),
        () =>
            given.SelectMany(each => each.CountedEntities())
                .Distinct()
                .ToList()
    )
{
    /// <summary>The stores imprinted by the blueprints, each one reading through the stores as those ahead imprint them.</summary>
    private static IStores ImprintedStores(IBlueprint[] blueprints, IStores stores, ICountedReads reads) =>
        blueprints.Length == 0
            ? stores
            : blueprints[^1]
                .Imprinted(
                    ImprintedStores(blueprints[..^1], stores, reads),
                    new ImprintedCountedReads(
                        reads,
                        readStores => ImprintedStores(blueprints[..^1], readStores, reads)
                    )
                );
}
