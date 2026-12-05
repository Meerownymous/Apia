using System.Data;
using Apia.Blobs;
using Apia.Memory.Branch;
using Apia.Memory.Store;
using Apia.Postgres;
using Apia.Query;
using Apia.Ram;
using Apia.Tests.Entities;
using Apia.Tests.Counting;
using Apia.Tests.Identity;
using Marten;
using NSubstitute;
using Xunit;

namespace Apia.Tests.Postgres;

/// <summary>The Postgres write path without a database: what the commit's session is told, and the turn it commits through.</summary>
public sealed class PostgresBranchTests
{
    [Fact]
    public async Task Commit_TellsItsOwnSession_ToStoreTheSavedEntity()
    {
        var committing = Substitute.For<IDocumentSession>();
        var store = Substitute.For<IDocumentStore>();
        store.LightweightSession().Returns(Substitute.For<IDocumentSession>());
        store.LightweightSession(IsolationLevel.Serializable).Returns(committing);
        var user = new User(Guid.NewGuid(), "Ada");
        var branch = new PostgresBranch(
            store,
            new ExampleIdentities(),
            new EmptyWarps(),
            new EmptyBlobs(),
            new RamContents(),
            new ProcessGuard(new SemaphoreSlim(1, 1)),
            new EmptyStores<IDocumentSession>());
        await branch.Save(user);
        await branch.Commit();

        committing.Received().Store(user);
    }

    [Fact]
    public async Task Commit_TellsItsOwnSession_ToDeleteTheRemovedEntity()
    {
        var committing = Substitute.For<IDocumentSession>();
        var store = Substitute.For<IDocumentStore>();
        store.LightweightSession().Returns(Substitute.For<IDocumentSession>());
        store.LightweightSession(IsolationLevel.Serializable).Returns(committing);
        var id = Guid.NewGuid();
        var branch = new PostgresBranch(
            store,
            new ExampleIdentities(),
            new EmptyWarps(),
            new EmptyBlobs(),
            new RamContents(),
            new ProcessGuard(new SemaphoreSlim(1, 1)),
            new EmptyStores<IDocumentSession>());
        await branch.Delete<User>(id);
        await branch.Commit();

        committing.Received().Delete<User>(id);
    }

    [Fact]
    public async Task Commit_SavesTheSessionItOpened()
    {
        var committing = Substitute.For<IDocumentSession>();
        var store = Substitute.For<IDocumentStore>();
        store.LightweightSession().Returns(Substitute.For<IDocumentSession>());
        store.LightweightSession(IsolationLevel.Serializable).Returns(committing);
        var branch = new PostgresBranch(
            store,
            new ExampleIdentities(),
            new EmptyWarps(),
            new EmptyBlobs(),
            new RamContents(),
            new ProcessGuard(new SemaphoreSlim(1, 1)),
            new EmptyStores<IDocumentSession>());
        await branch.Save(new User(Guid.NewGuid(), "Ada"));
        await branch.Commit();

        await committing.Received().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Commit_OpensASerializableSession()
    {
        var store = Substitute.For<IDocumentStore>();
        store.LightweightSession().Returns(Substitute.For<IDocumentSession>());
        store.LightweightSession(IsolationLevel.Serializable).Returns(Substitute.For<IDocumentSession>());
        var branch = new PostgresBranch(
            store,
            new ExampleIdentities(),
            new EmptyWarps(),
            new EmptyBlobs(),
            new RamContents(),
            new ProcessGuard(new SemaphoreSlim(1, 1)),
            new EmptyStores<IDocumentSession>());
        await branch.Save(new User(Guid.NewGuid(), "Ada"));
        await branch.Commit();

        store.Received().LightweightSession(IsolationLevel.Serializable);
    }

    [Fact]
    public async Task Commit_TellsItsOwnSessionNothing_WhenNothingWasStaged()
    {
        var committing = Substitute.For<IDocumentSession>();
        var store = Substitute.For<IDocumentStore>();
        store.LightweightSession().Returns(Substitute.For<IDocumentSession>());
        store.LightweightSession(IsolationLevel.Serializable).Returns(committing);
        var branch = new PostgresBranch(
            store,
            new ExampleIdentities(),
            new EmptyWarps(),
            new EmptyBlobs(),
            new RamContents(),
            new ProcessGuard(new SemaphoreSlim(1, 1)),
            new EmptyStores<IDocumentSession>());
        await branch.Commit();

        committing.DidNotReceive().Store(Arg.Any<User>());
    }

    [Fact]
    public async Task Commit_RunsThroughTheTurnItWasGiven()
    {
        var flight = new List<int>();
        var store = Substitute.For<IDocumentStore>();
        store.LightweightSession().Returns(Substitute.For<IDocumentSession>());
        store.LightweightSession(IsolationLevel.Serializable).Returns(Substitute.For<IDocumentSession>());
        var branch = new PostgresBranch(
            store,
            new ExampleIdentities(),
            new EmptyWarps(),
            new EmptyBlobs(),
            new RamContents(),
            new RecordedGuard(new ProcessGuard(new SemaphoreSlim(1, 1)), flight),
            new EmptyStores<IDocumentSession>());
        await branch.Save(new User(Guid.NewGuid(), "Ada"));
        await branch.Commit();

        Assert.Single(flight);
    }

    [Fact]
    public async Task Commit_OpensNoMoreTransactionsAtOnce_ThanTheTurnAdmits()
    {
        var flight = new List<int>();
        var committing = Substitute.For<IDocumentSession>();
        committing.SaveChangesAsync(Arg.Any<CancellationToken>()).Returns(_ => Task.Delay(20));
        var store = Substitute.For<IDocumentStore>();
        store.LightweightSession().Returns(Substitute.For<IDocumentSession>());
        store.LightweightSession(IsolationLevel.Serializable).Returns(committing);
        var branches = new PostgresBranches(
            store,
            new ExampleIdentities(),
            new EmptyWarps(),
            new EmptyBlobs(),
            new RamContents(),
            new RecordedGuard(new ProcessGuard(new SemaphoreSlim(2, 2)), flight),
            new EmptyStores<IDocumentSession>());
        await Task.WhenAll(Enumerable.Range(0, 16).Select(async index =>
        {
            var branch = branches.Branch();
            await branch.Save(new User(Guid.NewGuid(), $"user-{index}"));
            await branch.Commit();
        }));

        Assert.Equal(2, flight.Max());
    }
}
