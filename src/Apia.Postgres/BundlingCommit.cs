using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using System.Linq.Expressions;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Store;
using Marten;
using Npgsql;
using OneOf;
using Member = (
    Apia.Memory.Branch.IStagings Staged,
    System.Threading.Tasks.TaskCompletionSource<OneOf.OneOf<Apia.Memory.Branch.Commit.Committed, Apia.None>> Answer
);
using Profiled = (
    (
        Apia.Memory.Branch.IStagings Staged,
        System.Threading.Tasks.TaskCompletionSource<OneOf.OneOf<Apia.Memory.Branch.Commit.Committed, Apia.None>> Answer
    ) Member,
    System.Collections.Generic.IReadOnlyCollection<Apia.Memory.Branch.Commit.Changed> Writes
);

namespace Apia.Postgres;

/// <summary>Commit that writes the staged changes of several waiting callers as one bundle.</summary>
// Each caller gets the outcome its changes would have alone.
public sealed class BundlingCommit : CommitEnvelope
{
    private const int MAX_BUNDLE_MEMBERS = 64;

    /// <summary>Most entities one member may save or remove.</summary>
    private const int MAX_MEMBER_WRITES = 64;

    private const int MAX_RUNNING_BUNDLES = 3;

    /// <summary>Members that must wait to start a bundle while another is being written.</summary>
    private const int MIN_WAITING_MEMBERS = 3;

    /// <summary>Commit that bundles all staged changes, except those of an added store.</summary>
    public BundlingCommit(
        IDocumentStore store, IChangeStagingStores<IDocumentSession> changeStagingStores, ICommit inner
    )
        : this(
            store,
            changeStagingStores,
            inner,
            new SemaphoreSlim(MAX_RUNNING_BUNDLES, MAX_RUNNING_BUNDLES)
        )
    {
    }

    /// <summary>Commit that writes as many bundles at once as the semaphore admits.</summary>
    public BundlingCommit(
        IDocumentStore store,
        IChangeStagingStores<IDocumentSession> changeStagingStores,
        ICommit inner,
        SemaphoreSlim leads
    )
        : this(
            store,
            changeStagingStores,
            inner,
            new ConcurrentQueue<Member>(),
            leads,
            new StrongBox<int>(0)
        )
    {
    }

    /// <summary>Commit that bundles the queued members while it leads.</summary>
    private BundlingCommit(
        IDocumentStore store,
        IChangeStagingStores<IDocumentSession> changeStagingStores,
        ICommit inner,
        ConcurrentQueue<Member> waiting,
        SemaphoreSlim lead,
        StrongBox<int> running
    )
        : base(async staged =>
        {
            var member = (
                Staged: staged,
                Answer: new TaskCompletionSource<OneOf<Committed, None>>(TaskCreationOptions.RunContinuationsAsynchronously)
            );
            waiting.Enqueue(member);
            // If no bundle is being written, a commit leads one itself, so a single writer waits for nobody. Otherwise
            // a bundle starts only once enough members wait.
            // Interlocked makes sure that the member is in the queue before the bundles are counted, so none is left
            // waiting.
            if ((Interlocked.CompareExchange(ref running.Value, 0, 0) == 0 || waiting.Count >= MIN_WAITING_MEMBERS) && lead.Wait(0))
                await Led(store, changeStagingStores, inner, waiting, lead, running);
            return await member.Answer.Task
                .Match(
                    committed => Task.FromResult<OneOf<Committed, Stale>>(committed),
                    _ => inner.Write(staged)
                ).Unwrap();
        })
    {
    }

    /// <summary>Writes the waiting members as one bundle, then starts the next for later ones.</summary>
    private static async Task Led(
        IDocumentStore store,
        IChangeStagingStores<IDocumentSession> changeStagingStores,
        ICommit inner,
        ConcurrentQueue<Member> waiting,
        SemaphoreSlim lead,
        StrongBox<int> running
    )
    {
        Interlocked.Increment(ref running.Value);
        try
        {
            await Bundled(
                store,
                changeStagingStores,
                inner,
                Taken(waiting)
            );
        }
        finally
        {
            Interlocked.Decrement(ref running.Value);
            lead.Release();
        }
        // A member that arrived while the bundle was written could not lead, so a new bundle starts for it.
        if (!waiting.IsEmpty && lead.Wait(0))
            _ = Task.Run(() => Led(store, changeStagingStores, inner, waiting, lead, running));
    }

    /// <summary>Waiting members in order of arrival, up to the size of one bundle.</summary>
    private static IReadOnlyList<Member> Taken(ConcurrentQueue<Member> waiting)
    {
        var taken = new List<Member>();
        while (taken.Count < MAX_BUNDLE_MEMBERS && waiting.TryDequeue(out var member))
            taken.Add(member);
        return taken;
    }

    /// <summary>Writes the independent members as one, and answers None to the others.</summary>
    private static async Task Bundled(
        IDocumentStore store,
        IChangeStagingStores<IDocumentSession> changeStagingStores,
        ICommit inner,
        IReadOnlyList<Member> members
    )
    {
        try
        {
            var accepted = members.Count > 1
                ? await Accepted(store, changeStagingStores, members)
                : [];
            if (accepted.Count > 1)
                await Write(inner, accepted);
        }
        catch (Exception)
        {
            // If a bundle is refused, nobody knows which member caused it. So each commits alone and gets its own
            // failure.
        }
        finally
        {
            // A member without an answer gets None here and then commits alone.
            foreach (var member in members)
                member.Answer.TrySetResult(new None());
        }
    }

    /// <summary>Writes the members as one and answers each.</summary>
    // If the database is lost during the commit, each gets that failure.
    private static async Task Write(ICommit inner, IReadOnlyList<Profiled> accepted)
    {
        try
        {
            (
                await inner.Write(
                    accepted.Select(each => each.Member.Staged)
                        .Aggregate((first, second) => new JoinedStagings(first, second))
                )
            ).Switch(
                _ =>
                {
                    foreach (var each in accepted)
                        each.Member.Answer.TrySetResult(
                            new Committed(each.Writes)
                        );
                },
                _ => { }
            );
        }
        catch (Exception exception) when (LosesTheDatabase(exception))
        {
            // The members may be stored already. If one committed again, it would take its own change for that of
            // another.
            foreach (var each in accepted)
                each.Member.Answer.TrySetException(exception);
        }
    }

    /// <summary>Whether the connection was lost, so nobody knows if the commit succeeded.</summary>
    private static bool LosesTheDatabase(Exception exception) =>
        // .NET tells failures apart by their class alone, and no catch clause sees the ones they wrap.
#pragma warning disable STRICT1022
        exception is NpgsqlException and not PostgresException
            || (exception.InnerException is { } innerException && LosesTheDatabase(innerException));
#pragma warning restore STRICT1022

    /// <summary>Members that can be written together, each with its writes, in their order.</summary>
    // Leaves out a member with an entity of an added store, with too many writes, or that touches what an earlier one
    // writes.
    private static async Task<IReadOnlyList<Profiled>> Accepted(
        IDocumentStore store, IChangeStagingStores<IDocumentSession> changeStagingStores, IReadOnlyList<Member> members
    )
    {
        // The session is only used to ask for the added stores, so it opens no connection.
        await using var asking = store.LightweightSession();
        var accepted = new List<Profiled>();
        var written = new HashSet<Changed>();
        foreach (var member in members)
        {
            var reads = new List<Changed>();
            var added = new List<Type>();
            var changes = member.Staged.Changes(
                new ReadNotingStores(changeStagingStores, asking, reads, added)
            );
            var writes = changes.Writes();
            await changes.StaleReads();
            // In one transaction, a member would read what an earlier one wrote. Alone, it would read what was stored
            // before.
            if (added.Count == 0
                && writes.Count <= MAX_MEMBER_WRITES
                && !reads.Concat(writes)
                    .Any(written.Contains)
            )
            {
                accepted.Add((member, writes));
                written.UnionWith(writes);
            }
        }
        return accepted;
    }

    /// <summary>Stores that note the entities read, and the kinds of entity in an added store.</summary>
    private sealed class ReadNotingStores(
        IChangeStagingStores<IDocumentSession> changeStagingStores,
        IDocumentSession asking,
        ICollection<Changed> reads,
        ICollection<Type> added
    )
        : IStores
    {
        public IStore<T> Store<T>()
        {
            changeStagingStores.Store<T>(asking)
                .Switch(_ => added.Add(typeof(T)), _ => { });
            return new ReadNotingStore<T>(reads);
        }
    }

    /// <summary>Empty store that notes the ids whose versions it is asked for.</summary>
    private sealed class ReadNotingStore<T>(ICollection<Changed> reads)
        : StoreEnvelope<T>(
            id =>
                Task.FromResult<OneOf<Versioned<T>, NotFound>>(
                    new NotFound(id)
                ),
            ids =>
            {
                foreach (var id in ids)
                    reads.Add(
                        new Changed(typeof(T), id)
                    );
                return Task.FromResult<IReadOnlyDictionary<Guid, Guid>>(new Dictionary<Guid, Guid>());
            },
            AsyncEnumerable.Empty<T>,
            (Expression<Func<T, bool>>[] _) => AsyncEnumerable.Empty<T>(),
            (_, _, _) => Task.CompletedTask
        );
}
