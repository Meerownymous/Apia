using Apia.Identity;
using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Store;
using Apia.Postgres;
using Apia.Tests.Entities;
using Apia.Tests.Identity;
using Apia.Tests.Query;
using JasperFx;
using Marten;
using Npgsql;
using OneOf;
using Xunit;

namespace Apia.Tests.Postgres;

/// <summary>Commits that wait at the same time, written as one bundle on a real database.</summary>
public sealed class BundlingCommitTests
{
    /// <summary>The leads of a bundling commit, every one held while the members gather.</summary>
    private const int LEADS = 3;

    /// <summary>The posts that a member too large for a bundle saves.</summary>
    private const int LARGE_MEMBER_POSTS = 1000;

    [SkippableFact]
    public async Task Commit_WritesTheCommitsThatWaitTogetherInOneTransaction()
    {
        var documents = Documents();
        var writes = new List<int>();

        Assert.Equal(
            ("committed committed committed committed", "8"),
            await Outcomes(
                documents,
                new WriteNotingCommit(
                    TableCreatingCommit(documents, new EmptyChangeStagingStores<IDocumentSession>()),
                    writes
                ),
                new EmptyChangeStagingStores<IDocumentSession>(),
                writes,
                [NewPostSaved, NewPostSaved, NewPostSaved, NewPostSaved]
            )
        );
    }

    [SkippableFact]
    public async Task Commit_RaisesTheCountOfPosts_OnceForEachMemberOfTheBundle()
    {
        var documents = Documents();
        var writes = new List<int>();
        var outcomes = await Outcomes(
            documents,
            new WriteNotingCommit(
                TableCreatingCommit(documents, new EmptyChangeStagingStores<IDocumentSession>()),
                writes
            ),
            new EmptyChangeStagingStores<IDocumentSession>(),
            writes,
            [NewPostSaved, NewPostSaved]
        );

        // One write of two posts and their two revisions shows that both members went as one bundle.
        Assert.Equal(
            ("4", 2L),
            (outcomes.Writes, await PostCommitCount(documents))
        );
    }

    [SkippableFact]
    public async Task Commit_AnswersStaleToTheMemberWhoseReadMoved_AndCommitsTheOthers()
    {
        var documents = Documents();
        var writes = new List<int>();
        var post = await Stored(documents, NewPost());

        Assert.Equal(
            "committed stale committed",
            (
                await Outcomes(
                    documents,
                    new WriteNotingCommit(
                        TableCreatingCommit(documents, new EmptyChangeStagingStores<IDocumentSession>()),
                        writes
                    ),
                    new EmptyChangeStagingStores<IDocumentSession>(),
                    writes,
                    [
                        NewPostSaved,
                        async (memorizing, branch) =>
                        {
                            await branch.Entities<Post>()
                                .Entity(post.PostId);
                            var meddling = memorizing.NewBranch();
                            await meddling.Save(post with { LikeCount = 7 });
                            await meddling.Commit();
                            await branch.Save(post with { LikeCount = 1 });
                        },
                        NewPostSaved
                    ]
                )
            ).Outcomes
        );
    }

    [SkippableFact]
    public async Task Commit_FailsTheFailingMemberAlone_AndCommitsTheOthers()
    {
        var documents = Documents();
        var writes = new List<int>();
        var poisoned = NewPost();

        Assert.Equal(
            "committed failed committed",
            (
                await Outcomes(
                    documents,
                    new PostRefusingCommit(
                        new WriteNotingCommit(
                            TableCreatingCommit(documents, new EmptyChangeStagingStores<IDocumentSession>()),
                            writes
                        ),
                        poisoned.PostId
                    ),
                    new EmptyChangeStagingStores<IDocumentSession>(),
                    writes,
                    [
                        NewPostSaved,
                        (_, branch) => branch.Save(poisoned),
                        NewPostSaved
                    ]
                )
            ).Outcomes
        );
    }

    [SkippableFact]
    public async Task Commit_WritesTwoMembersAlone_WhereEachReadsWhatTheOtherWrites()
    {
        var documents = Documents();
        var writes = new List<int>();
        var stored = await Stored(documents, NewPost());
        var absent = NewPost();

        Assert.Equal(
            ("committed stale", "2"),
            InAnyOrder(
                await Outcomes(
                    documents,
                    new WriteNotingCommit(
                        TableCreatingCommit(documents, new EmptyChangeStagingStores<IDocumentSession>()),
                        writes
                    ),
                    new EmptyChangeStagingStores<IDocumentSession>(),
                    writes,
                    [
                        async (_, branch) =>
                        {
                            await branch.Entities<Post>()
                                .Entity(stored.PostId);
                            await branch.Save(absent);
                        },
                        async (_, branch) =>
                        {
                            await branch.Entities<Post>()
                                .Entity(absent.PostId);
                            await branch.Save(stored with { LikeCount = 1 });
                        }
                    ]
                )
            )
        );
    }

    [SkippableFact]
    public async Task Commit_WritesTwoMembersAlone_WhereBothCountThePostsTheyAddTo()
    {
        var documents = Documents();
        var writes = new List<int>();
        var author = Guid.NewGuid();

        Assert.Equal(
            ("committed stale", "2"),
            InAnyOrder(
                await Outcomes(
                    documents,
                    new WriteNotingCommit(
                        TableCreatingCommit(documents, new EmptyChangeStagingStores<IDocumentSession>()),
                        writes
                    ),
                    new EmptyChangeStagingStores<IDocumentSession>(),
                    writes,
                    [
                        (_, branch) => CountedAndAdded(branch, author),
                        (_, branch) => CountedAndAdded(branch, author)
                    ]
                )
            )
        );
    }

    [SkippableFact]
    public async Task Commit_WritesAVeryLargeMemberAlone_AndTheOthersAsOne()
    {
        var documents = Documents();
        var writes = new List<int>();

        Assert.Equal(
            ("committed committed committed", "4 1001"),
            await Outcomes(
                documents,
                new WriteNotingCommit(
                    TableCreatingCommit(documents, new EmptyChangeStagingStores<IDocumentSession>()),
                    writes
                ),
                new EmptyChangeStagingStores<IDocumentSession>(),
                writes,
                [
                    NewPostSaved,
                    async (_, branch) =>
                    {
                        foreach (var index in Enumerable.Range(0, LARGE_MEMBER_POSTS))
                            await branch.Save(NewPost() with { Content = $"post {index}" });
                    },
                    NewPostSaved
                ]
            )
        );
    }

    [SkippableFact]
    public async Task Commit_FailsEveryMemberOfABundle_WhereItLosesItsConnection()
    {
        var documents = Documents();
        var writes = new List<int>();

        Assert.Equal(
            ("failed failed failed", "6"),
            await Outcomes(
                documents,
                new WriteNotingCommit(
                    new ConnectionLosingCommit(
                        TableCreatingCommit(documents, new EmptyChangeStagingStores<IDocumentSession>())
                    ),
                    writes
                ),
                new EmptyChangeStagingStores<IDocumentSession>(),
                writes,
                [NewPostSaved, NewPostSaved, NewPostSaved]
            )
        );
    }

    [SkippableFact]
    public async Task Commit_FailsEveryMember_WhereTheDatabaseIsOutOfReach()
    {
        var documents = Documents();

        Assert.Equal(
            "failed failed failed",
            (
                await Outcomes(
                    documents,
                    new PostgresCommit(
                        Documents(
                            new NpgsqlConnectionStringBuilder(RequiredConnection())
                            {
                                Port = 1,
                                Timeout = 1
                            }.ConnectionString,
                            documents
                        ),
                        new ExampleIdentities(),
                        new EmptyChangeStagingStores<IDocumentSession>(),
                        session =>
                            new PostgresCommitCounts(
                                session,
                                new PostgresCountTable(documents)
                            )
                    ),
                    new EmptyChangeStagingStores<IDocumentSession>(),
                    [],
                    [NewPostSaved, NewPostSaved, NewPostSaved]
                )
            ).Outcomes
        );
    }

    [SkippableFact]
    public async Task Commit_WritesTheMemberOfAnAddedStoreAlone_AndTheOthersAsOne()
    {
        var documents = Documents();
        var writes = new List<int>();
        var addedStores = new EmptyChangeStagingStores<IDocumentSession>()
            .With(session =>
                new PostgresStore<User>(
                    session,
                    new UserIdentity()
                )
            );

        Assert.Equal(
            ("committed committed committed", "2 4"),
            await Outcomes(
                documents,
                new WriteNotingCommit(
                    TableCreatingCommit(documents, addedStores),
                    writes
                ),
                addedStores,
                writes,
                [
                    NewPostSaved,
                    (_, branch) =>
                        branch.Save(
                            new User(Guid.NewGuid(), "Ada")
                        ),
                    NewPostSaved
                ]
            )
        );
    }

    /// <summary>
    /// What came of each member and the sizes the writes of the inner commit came in, the last member leading all others.
    /// </summary>
    private static async Task<(string Outcomes, string Writes)> Outcomes(
        IDocumentStore documents,
        ICommit inner,
        IChangeStagingStores<IDocumentSession> changeStagingStores,
        List<int> writes,
        IReadOnlyList<Func<IMemorizing, IBranch, Task>> works
    )
    {
        var leads = new SemaphoreSlim(LEADS, LEADS);
        var entered = new CountdownEvent(works.Count - 1);
        var stores = new PostgresStores(documents.LightweightSession(), new ExampleIdentities(), changeStagingStores);
        // Composed as a Postgres memory composes its commit: a refused commit asks its reads again and tries anew.
        var memorizing = new StoreMemorizing(
            stores,
            new ExampleIdentities(),
            new ProcessGuard(
                new SemaphoreSlim(works.Count + 1, works.Count + 1)
            ),
            new RetryingCommit(
                stores,
                new EntryNotingCommit(
                    new BundlingCommit(documents, changeStagingStores, inner, leads),
                    entered
                )
            )
        );
        var branches = new List<IBranch>();
        foreach (var work in works)
        {
            var branch = memorizing.NewBranch();
            await work(memorizing, branch);
            branches.Add(branch);
        }
        writes.Clear();
        foreach (var _ in Enumerable.Range(0, LEADS))
            await leads.WaitAsync();
        var waiting = branches.SkipLast(1)
            .Select(branch => Outcome(branch.Commit()))
            .ToList();
        // Every member but the last waits, for each lead is held; the last one finds them free and leads all.
        await Task.Run(() =>
            entered.Wait(
                TimeSpan.FromSeconds(30)
            )
        );
        leads.Release(LEADS);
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

    /// <summary>The outcomes in the order of their names, whichever member came first.</summary>
    private static (string Outcomes, string Writes) InAnyOrder((string Outcomes, string Writes) outcomes) =>
        (
            string.Join(
                ' ',
                outcomes.Outcomes.Split(' ')
                    .Order()
            ),
            outcomes.Writes
        );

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

    /// <summary>Stages a new post in the branch.</summary>
    private static Task NewPostSaved(IMemorizing _, IBranch branch) => branch.Save(NewPost());

    /// <summary>Counts the posts of the author in the branch and stages one more of them.</summary>
    private static async Task CountedAndAdded(IBranch branch, Guid author)
    {
        await branch.Recall()
            .Projection(
                new PostCountQuery(author)
            );
        await branch.Save(NewPost() with { AuthorId = author });
    }

    /// <summary>The post, stored in a commit of its own.</summary>
    private static async Task<Post> Stored(IDocumentStore documents, Post post)
    {
        var branch = new StoreMemorizing(
            new PostgresStores(documents.LightweightSession(), new ExampleIdentities(), new EmptyChangeStagingStores<IDocumentSession>()),
            new ExampleIdentities(),
            TableCreatingCommit(documents, new EmptyChangeStagingStores<IDocumentSession>())
        ).NewBranch();
        await branch.Save(post);
        await branch.Commit();
        return post;
    }

    /// <summary>The commit count of posts in the documents.</summary>
    private static async Task<long> PostCommitCount(IDocumentStore documents)
    {
        await using var session = documents.LightweightSession();
        return await new PostgresCountTable(documents)
            .Count<Post>(session);
    }

    /// <summary>
    /// The commit of a Postgres memory into the documents, which counts the commits of every entity in a table it creates
    /// ahead.
    /// </summary>
    private static ICommit TableCreatingCommit(
        IDocumentStore documents, IChangeStagingStores<IDocumentSession> changeStagingStores
    ) =>
        new CountTableCreatingCommit(
            new PostgresCountTable(documents),
            new PostgresCommit(
                documents,
                new ExampleIdentities(),
                changeStagingStores,
                session =>
                    new PostgresCommitCounts(
                        session,
                        new PostgresCountTable(documents)
                    )
            )
        );

    private static Post NewPost() => new(Guid.NewGuid(), Guid.NewGuid(), "post", 0, DateTime.UnixEpoch);

    /// <summary>A Marten store over a schema of its own.</summary>
    private static IDocumentStore Documents() =>
        DocumentStore.For(options =>
        {
            options.Connection($"{RequiredConnection()};Connection Idle Lifetime=1;Connection Pruning Interval=1");
            options.AutoCreateSchemaObjects = AutoCreate.All;
            options.DatabaseSchemaName = $"apia_{Guid.NewGuid():N}";
            options.Schema.For<User>()
                .Identity(user => user.UserId);
            options.Schema.For<Post>()
                .Identity(post => post.PostId);
        });

    /// <summary>A Marten store at the connection string, over the schema of the given store.</summary>
    private static IDocumentStore Documents(string connection, IDocumentStore given) =>
        DocumentStore.For(options =>
        {
            options.Connection(connection);
            options.DatabaseSchemaName = given.Options.DatabaseSchemaName;
            options.Schema.For<Post>()
                .Identity(post => post.PostId);
        });

    private static string RequiredConnection()
    {
        var connection = Environment.GetEnvironmentVariable("APIA_POSTGRES_CONNECTION") ?? string.Empty;
        Skip.If(
            connection.Length == 0,
            "Postgres was not exercised: APIA_POSTGRES_CONNECTION is not set, so no database was available"
        );
        return connection;
    }

    /// <summary>The given commit, which notes once it is handed the staged changes.</summary>
    private sealed class EntryNotingCommit(ICommit inner, CountdownEvent entered)
        : CommitEnvelope(staged =>
        {
            var written = inner.Write(staged);
            if (entered.CurrentCount > 0)
                entered.Signal();
            return written;
        });

    /// <summary>The given commit, noting how many entities each write saves or removes.</summary>
    private sealed class WriteNotingCommit(ICommit inner, List<int> writes)
        : CommitEnvelope(staged =>
        {
            lock (writes)
                writes.Add(
                    staged.Changes(new NoStores())
                        .Writes()
                        .Count
                );
            return inner.Write(staged);
        });

    /// <summary>The given commit, which refuses every write that saves the post.</summary>
    private sealed class PostRefusingCommit(ICommit inner, Guid postId)
        : CommitEnvelope(staged =>
            staged.Changes(new NoStores())
                .Writes()
                .Contains(
                    new Changed(typeof(Post), postId)
                )
                    ? throw new InvalidOperationException($"The post {postId} is refused.")
                    : inner.Write(staged)
        );

    /// <summary>The given commit, which loses its connection once a write of several members is stored.</summary>
    private sealed class ConnectionLosingCommit(ICommit inner)
        : CommitEnvelope(async staged => await
            inner.Write(staged)
                .Match<Committed, Stale, OneOf<Committed, Stale>>(
                    // A write of one member saves a post and renews a revision.
                    committed => committed.Changes.Count > 2 ? throw new NpgsqlException("The connection was lost.") : committed,
                    stale => stale
                )
        );

    /// <summary>Stores that hold nothing.</summary>
    private sealed class NoStores : IStores
    {
        public IStore<T> Store<T>() => new NoStore<T>();

        /// <summary>A store that holds nothing and takes no write.</summary>
        private sealed class NoStore<T>()
            : StoreEnvelope<T>(
                id =>
                    Task.FromResult<OneOf<Versioned<T>, NotFound>>(
                        new NotFound(id)
                    ),
                _ => Task.FromResult<IReadOnlyDictionary<Guid, Guid>>(new Dictionary<Guid, Guid>()),
                AsyncEnumerable.Empty<T>,
                _ => AsyncEnumerable.Empty<T>(),
                (_, _, _) => Task.CompletedTask
            );
    }
}
