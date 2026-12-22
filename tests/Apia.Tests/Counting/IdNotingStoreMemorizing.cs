using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Store;
using Apia.Ram;
using Apia.Tests.Identity;

namespace Apia.Tests.Counting;

/// <summary>A memorizing in the process, on stores that note every id they are asked for.</summary>
public sealed class IdNotingStoreMemorizing : MemorizingEnvelope
{
    /// <summary>A memorizing of the example entities, noting the asked ids one entry per read.</summary>
    public IdNotingStoreMemorizing(List<IReadOnlyCollection<Guid>> askedIds)
        : this(
            new Lazy<IMemorizing>(() => Memorizing(askedIds))
        )
    {
    }

    private IdNotingStoreMemorizing(Lazy<IMemorizing> inner) : base(() => inner.Value.NewBranch()) { }

    private static IMemorizing Memorizing(List<IReadOnlyCollection<Guid>> askedIds)
    {
        var identities = new ExampleBlueprint()
            .Identities();
        var changeSet = new RamWritingChangeSet();
        var stores = new IdNotingStores(
            new RamStores(identities, changeSet),
            askedIds
        );
        var guard = new ProcessGuard(
            new SemaphoreSlim(1, 1)
        );
        return new StoreMemorizing(
            new TurnTakingStores(guard, stores),
            identities,
            new TurnTakingCommit(
                guard,
                new WritingPublishingCommit(
                    changeSet,
                    new StoreCommit(stores)
                )
            )
        );
    }
}
