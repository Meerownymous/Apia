using Apia.Postgres;
using Apia.Tests.Entities;
using Marten;
using Marten.Services;
using Xunit;

namespace Apia.Tests.Postgres;

public sealed class IsDecidedByTheDatabaseTests
{
    [Fact]
    public void Holds_WhereTheSessionStoresAPlainDocument() =>
        Assert.True(
            Fact(_ => { })
                .Holds()
        );

    [Fact]
    public void Fails_WhereMartenComparesTheVersionOfTheDocument() =>
        Assert.False(
            Fact(options =>
                options.Schema.For<Post>()
                    .UseOptimisticConcurrency(true)
            ).Holds()
        );

    [Fact]
    public void Fails_WhereMartenComparesTheRevisionOfTheDocument() =>
        Assert.False(
            Fact(options =>
                options.Schema.For<Post>()
                    .UseNumericRevisions(true)
            ).Holds()
        );

    [Fact]
    public void Fails_WhereMartenMayReorderTheDocumentBehindAnother() =>
        Assert.False(
            Fact(options =>
                options.Schema.For<Post>()
                    .ForeignKey<User>(post => post.AuthorId)
            ).Holds()
        );

    [Fact]
    public void Fails_WhereAListenerMayQueueMore() =>
        Assert.False(
            Fact(options =>
                options.Listeners.Add(
                    new IdleListener()
                )
            ).Holds()
        );

    /// <summary>The fact about a session that stores one post in a document store of these options.</summary>
    private static IFact Fact(Action<StoreOptions> configured)
    {
        var session = DocumentStore.For(options =>
        {
            // The session stores without a connection, so no database is asked.
            options.Connection("Host=localhost");
            options.Schema.For<Post>()
                .Identity(post => post.PostId);
            options.Schema.For<User>()
                .Identity(user => user.UserId);
            configured(options);
        }).LightweightSession();
        session.Store(
            new Post(Guid.NewGuid(), Guid.NewGuid(), "post", 0, DateTime.UnixEpoch)
        );
        return new IsDecidedByTheDatabase(session);
    }

    private sealed class IdleListener : DocumentSessionListenerBase;
}
