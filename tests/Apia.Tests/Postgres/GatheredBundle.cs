using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Store;
using Apia.Postgres;
using Apia.Test.Shared.Seeding;
using Apia.Tests.Identity;
using Marten;
using OneOf;

namespace Apia.Tests.Postgres;

/// <summary>Members that all wait at a bundling commit over the given one, the last of them leading all others.</summary>
public sealed class GatheredBundle(
    IDocumentStore documents,
    ICommit bundledCommit,
    IChangeStagingStores<IDocumentSession> changeStagingStores,
    params IPlantable[] members
)
    : IBundle
{
    /// <summary>The bundles a bundling commit runs at once.</summary>
    private const int RUNNING_BUNDLES = 3;

    /// <summary>The members over a commit of seldom written posts.</summary>
    public GatheredBundle(IDocumentStore documents, params IPlantable[] members)
        : this(
            documents,
            new SeldomWrittenPostCommit(documents),
            members
        )
    {
    }

    /// <summary>The members over the given commit, with no store added to those of Postgres.</summary>
    public GatheredBundle(IDocumentStore documents, ICommit bundledCommit, params IPlantable[] members)
        : this(documents, bundledCommit, new EmptyChangeStagingStores<IDocumentSession>(), members)
    {
    }

    public async Task<(string Outcomes, string Writes)> Outcome()
    {
        var writes = new List<int>();
        var runningBundles = new SemaphoreSlim(RUNNING_BUNDLES, RUNNING_BUNDLES);
        var entryCountdown = new CountdownEvent(members.Length - 1);
        var memorizing = Memorizing(writes, runningBundles, entryCountdown);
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
            .Select(branch => Outcome(branch.Commit()))
            .ToList();
        // Every member but the last waits, for each place of a running bundle is held; the last one finds them free and
        // leads all.
        await Task.Run(() =>
            entryCountdown.Wait(
                TimeSpan.FromSeconds(30)
            )
        );
        runningBundles.Release(RUNNING_BUNDLES);
        waiting.Add(
            Outcome(branches[^1].Commit())
        );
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
    }

    /// <summary>A memorizing whose refused commit asks its reads again and tries anew.</summary>
    private IMemorizing Memorizing(List<int> writes, SemaphoreSlim runningBundles, CountdownEvent entryCountdown)
    {
        var stores = new PostgresStores(documents.LightweightSession(), new ExampleIdentities(), changeStagingStores);
        return new StoreMemorizing(
            stores,
            new ExampleIdentities(),
            new ProcessGuard(
                new SemaphoreSlim(members.Length + 1, members.Length + 1)
            ),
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

    /// <summary>What came of the commit: committed, stale or failed.</summary>
    private static async Task<string> Outcome(Task<OneOf<Committed, Stale>> commit)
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

    /// <summary>The given commit, which notes once it is handed the staged changes.</summary>
    private sealed class EntryNotingCommit(ICommit inner, CountdownEvent entryCountdown)
        : CommitEnvelope(staged =>
        {
            var written = inner.Write(staged);
            if (entryCountdown.CurrentCount > 0)
                entryCountdown.Signal();
            return written;
        });
}
