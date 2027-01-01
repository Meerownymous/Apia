using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Store;
using Apia.Postgres;
using Apia.Test.Shared.Planting;
using Apia.Tests.Identity;
using Marten;
using OneOf;

namespace Apia.Tests.Postgres;

/// <summary>
/// Several members that wait at a bundling commit together, until the last one leads them all.
/// </summary>
public sealed class GatheredBundle(
    IDocumentStore documents,
    ICommit bundledCommit,
    IChangeStagingStores<IDocumentSession> changeStagingStores,
    params IPlantable[] members
)
    : BundleEnvelope(async () =>
    {
        var writes = new List<int>();
        var runningBundles = new SemaphoreSlim(RUNNING_BUNDLES, RUNNING_BUNDLES);
        var entryCountdown = new CountdownEvent(members.Length - 1);
        var memorizing = RetryingMemorizing(
            documents,
            bundledCommit,
            changeStagingStores,
            members.Length,
            writes,
            runningBundles,
            entryCountdown
        );
        var branches = new List<IBranch>();
        foreach (var member in members)
        {
            var branch = memorizing.NewBranch();
            await member.Stage(branch);
            branches.Add(branch);
        }
        foreach (var _ in Enumerable.Range(0, RUNNING_BUNDLES))
            await runningBundles.WaitAsync();
        var waiting = branches.SkipLast(1)
            .Select(branch => OutcomeAsText(branch.Commit()))
            .ToList();
        await Task.Run(() =>
            entryCountdown.Wait(TimeSpan.FromSeconds(30))
        );
        runningBundles.Release(RUNNING_BUNDLES);
        waiting.Add(OutcomeAsText(branches[^1].Commit()));
        return (
            string.Join(
                ' ',
                await Task.WhenAll(waiting)
            ),
            string.Join(
                ' ',
                writes.Distinct()
                    .Order()
            )
        );
    })
{
    private const int RUNNING_BUNDLES = 3;

    /// <summary>Members that go through a commit whose posts are seldom written.</summary>
    public GatheredBundle(IDocumentStore documents, params IPlantable[] members)
        : this(
            documents,
            new SeldomWrittenPostCommit(documents),
            members
        )
    {
    }

    /// <summary>Members that go through the given commit, without added stores.</summary>
    public GatheredBundle(IDocumentStore documents, ICommit bundledCommit, params IPlantable[] members)
        : this(documents, bundledCommit, new EmptyChangeStagingStores<IDocumentSession>(), members)
    {
    }

    private static IMemorizing RetryingMemorizing(
        IDocumentStore documents,
        ICommit bundledCommit,
        IChangeStagingStores<IDocumentSession> changeStagingStores,
        int memberCount,
        List<int> writes,
        SemaphoreSlim runningBundles,
        CountdownEvent entryCountdown
    )
    {
        var stores = new PostgresStores(documents.LightweightSession(), new ExampleIdentities(), changeStagingStores);
        return new StoreMemorizing(
            stores,
            new ExampleIdentities(),
            new ProcessGuard(new SemaphoreSlim(memberCount + 1, memberCount + 1)),
            new RetryingCommit(
                stores,
                new EntryNotingCommit(
                    new BundlingCommit(
                        documents,
                        changeStagingStores,
                        new WriteNotingCommit(bundledCommit, writes),
                        runningBundles
                    ),
                    entryCountdown
                )
            )
        );
    }

    private static async Task<string> OutcomeAsText(Task<OneOf<Committed, Stale>> commit)
    {
        string outcome;
        try
        {
            outcome = await commit.Match(_ => "committed", _ => "stale");
        }
        catch (Exception)
        {
            outcome = "failed";
        }
        return outcome;
    }

    /// <summary>Commit that signals when it gets staged changes.</summary>
    private sealed class EntryNotingCommit(ICommit inner, CountdownEvent entryCountdown)
        : CommitEnvelope(staged =>
        {
            var written = inner.Write(staged);
            if (entryCountdown.CurrentCount > 0)
                entryCountdown.Signal();
            return written;
        });
}
