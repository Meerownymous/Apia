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

/// <summary>The given commit, which writes the staged changes of several waiting callers as one bundle.</summary>
// Each caller gets the outcome that its changes would have alone.
public sealed class BundlingCommit : CommitEnvelope
{
    /// <summary>The most callers that one bundle takes.</summary>
    private const int MAX_BUNDLE_MEMBERS = 64;

    /// <summary>The most entities that one member of a bundle may save or remove.</summary>
    private const int MAX_MEMBER_WRITES = 64;

    /// <summary>The most bundles that are written at the same time.</summary>
    private const int MAX_RUNNING_BUNDLES = 3;

    /// <summary>How many members must wait to start a bundle while another one is being written.</summary>
    private const int MIN_WAITING_MEMBERS = 3;

    /// <summary>The given commit, which bundles all staged changes except those that an added store keeps.</summary>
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

    /// <summary>The given commit, which writes as many bundles at the same time as the semaphore admits.</summary>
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

    /// <summary>The given commit, which bundles the members in the queue while it leads.</summary>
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

    /// <summary>
    /// Writes the members that wait now as one bundle, and then lets those that came later start the next.
    /// </summary>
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

    /// <summary>The members that wait now, in the order they arrived, up to the size of one bundle.</summary>
    private static IReadOnlyList<Member> Taken(ConcurrentQueue<Member> waiting)
    {
        var taken = new List<Member>();
        while (taken.Count < MAX_BUNDLE_MEMBERS && waiting.TryDequeue(out var member))
            taken.Add(member);
        return taken;
    }

    /// <summary>
    /// Writes the independent members as one, and answers None to every other one.
    /// </summary>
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

    /// <summary>Whether the connection to the database was lost, so nobody knows whether it committed.</summary>
    private static bool LosesTheDatabase(Exception exception) =>
        // .NET tells failures apart by their class alone, and no catch clause sees the ones they wrap.
#pragma warning disable STRICT1022
        exception is NpgsqlException and not PostgresException
            || (exception.InnerException is { } innerException && LosesTheDatabase(innerException));
#pragma warning restore STRICT1022

    /// <summary>The members that can be written together, each with its writes, in their order.</summary>
    // A member is left out if an added store keeps one of its entities, if it writes too many, or if it touches what an
    // earlier one writes.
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

    /// <summary>Stores that note which entities were read, and which kinds of entity an added store keeps.</summary>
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

    /// <summary>A store without entities, which notes the ids whose versions it is asked for.</summary>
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
