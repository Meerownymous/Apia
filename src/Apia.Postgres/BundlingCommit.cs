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

/// <summary>
/// The given commit, which writes staged changes that wait for it at the same time as one; each answers as it would
/// alone.
/// </summary>
public sealed class BundlingCommit : CommitEnvelope
{
    /// <summary>The staged changes that one bundle takes at most.</summary>
    private const int MAX_BUNDLE_MEMBERS = 64;

    /// <summary>The entities that one member of a bundle saves or removes at most.</summary>
    private const int MAX_MEMBER_WRITES = 64;

    /// <summary>The bundles under way at once at most.</summary>
    private const int MAX_RUNNING_BUNDLES = 3;

    /// <summary>The waiting members that start a bundle beside one under way.</summary>
    private const int MIN_WAITING_MEMBERS = 3;

    /// <summary>
    /// The given commit, bundling the staged changes that no added store of the change staging stores keeps.
    /// </summary>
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

    /// <summary>The given commit, with as many bundles under way at once as the leads hold free.</summary>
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

    /// <summary>The given commit, bundling the waiting members while it holds a lead.</summary>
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
            // A commit that finds no bundle under way leads one itself, so a lone writer waits for nobody. A bundle beside
            // one under way waits until it has members enough.
            // Interlocked, so the member stands in the queue before the bundles are counted, and none is left waiting.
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

    /// <summary>Writes the members waiting now as one bundle, and hands the lead on to those that wait after them.</summary>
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
        // A member that arrived while the bundle was written found the lead taken, so a bundle of its own takes it.
        if (!waiting.IsEmpty && lead.Wait(0))
            _ = Task.Run(() => Led(store, changeStagingStores, inner, waiting, lead, running));
    }

    /// <summary>The members waiting now, in the order they arrived, as many as one bundle takes.</summary>
    private static IReadOnlyList<Member> Taken(ConcurrentQueue<Member> waiting)
    {
        var taken = new List<Member>();
        while (taken.Count < MAX_BUNDLE_MEMBERS && waiting.TryDequeue(out var member))
            taken.Add(member);
        return taken;
    }

    /// <summary>
    /// Writes the members that rest on no write of another as one, and answers every other one that it commits alone.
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
            // A bundle that is refused says nothing about any one member, so each commits alone and meets the failure itself.
        }
        finally
        {
            foreach (var member in members)
                member.Answer.TrySetResult(new None());
        }
    }

    /// <summary>
    /// Writes the members as one and answers each, with the failure where it leaves open whether they are stored.
    /// </summary>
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
            // The members may be stored already. One that committed again would take its own change for another's.
            foreach (var each in accepted)
                each.Member.Answer.TrySetException(exception);
        }
    }

    /// <summary>Whether the database fell silent, as the exception or one it wraps reports, where it may have committed.</summary>
    private static bool LosesTheDatabase(Exception exception) =>
        // .NET tells failures apart by their class alone, and no catch clause sees the ones they wrap.
#pragma warning disable STRICT1022
        exception is NpgsqlException and not PostgresException
            || (exception.InnerException is { } innerException && LosesTheDatabase(innerException));
#pragma warning restore STRICT1022

    /// <summary>
    /// The members, in order, that keep nothing in an added store and touch nothing an earlier one writes, each with its
    /// writes.
    /// </summary>
    private static async Task<IReadOnlyList<Profiled>> Accepted(
        IDocumentStore store, IChangeStagingStores<IDocumentSession> changeStagingStores, IReadOnlyList<Member> members
    )
    {
        // The session is asked for the added stores alone, and holds no connection.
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
            // Within one transaction a member would read what an earlier one wrote, where alone it read what was stored.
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

    /// <summary>Stores that note every entity a read was made of, and every entity an added store keeps.</summary>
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

    /// <summary>A store that holds nothing and notes the entities whose versions it is asked for.</summary>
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
