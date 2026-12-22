using Apia.Tests.Entities;
using Xunit;

namespace Apia.Tests.Postgres;

public sealed class IsDecidedByDatabaseTests
{
    [Fact]
    public void Holds_WhereTheSessionStoresAPlainDocument() =>
        Assert.True(
            new IsDecidedForPost(_ => { })
                .Holds()
        );

    [Fact]
    public void Fails_WhereMartenComparesTheVersionOfTheDocument() =>
        Assert.False(
            new IsDecidedForPost(options =>
                options.Schema.For<Post>()
                    .UseOptimisticConcurrency(true)
            ).Holds()
        );

    [Fact]
    public void Fails_WhereMartenComparesTheRevisionOfTheDocument() =>
        Assert.False(
            new IsDecidedForPost(options =>
                options.Schema.For<Post>()
                    .UseNumericRevisions(true)
            ).Holds()
        );

    [Fact]
    public void Fails_WhereMartenMayReorderTheDocumentBehindAnother() =>
        Assert.False(
            new IsDecidedForPost(options =>
                options.Schema.For<Post>()
                    .ForeignKey<User>(post => post.AuthorId)
            ).Holds()
        );

    [Fact]
    public void Fails_WhereAListenerMayQueueMore() =>
        Assert.False(
            new IsDecidedForPost(options =>
                options.Listeners.Add(
                    new IdleSessionListener()
                )
            ).Holds()
        );
}
