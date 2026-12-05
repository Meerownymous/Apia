using System.Data;
using Apia.Memory.Branch;
using Apia.Memory.Store;
using Apia.Postgres;
using Apia.Query;
using Apia.Tests.Entities;
using Apia.Tests.Counting;
using Apia.Tests.Identity;
using Marten;
using NSubstitute;
using Xunit;

namespace Apia.Tests.Postgres;

/// <summary>
/// The Postgres write path, guarded without a database. A save and a delete once built a value carrying
/// the call and never invoked it, so the session never heard of the change and the commit flushed
/// nothing. These tests ask the session what it was actually told, and they ask the serializable session
/// the commit opens for itself: that the write lands in that session is what puts it in the same
/// transaction as the comparison before it.
/// <para>
/// They ask the turn too. A Postgres memory used to open a serializable transaction for every unit of
/// work that committed, however many were committing, and a pool with fewer connections than that
/// turned each refusal into a wait for one — see
/// docs/adr/0017-a-postgres-memory-commits-as-widely-as-its-pool-carries.md.
/// </para>
/// </summary>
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
            new EmptyOverrides(),
            new ProcessGuard(new SemaphoreSlim(1, 1)));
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
            new EmptyOverrides(),
            new ProcessGuard(new SemaphoreSlim(1, 1)));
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
            new EmptyOverrides(),
            new ProcessGuard(new SemaphoreSlim(1, 1)));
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
            new EmptyOverrides(),
            new ProcessGuard(new SemaphoreSlim(1, 1)));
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
            new EmptyOverrides(),
            new ProcessGuard(new SemaphoreSlim(1, 1)));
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
            new EmptyOverrides(),
            new RecordedGuard(new ProcessGuard(new SemaphoreSlim(1, 1)), flight));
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
            new EmptyOverrides(),
            new RecordedGuard(new ProcessGuard(new SemaphoreSlim(2, 2)), flight));
        await Task.WhenAll(Enumerable.Range(0, 16).Select(async index =>
        {
            var branch = branches.Branch();
            await branch.Save(new User(Guid.NewGuid(), $"user-{index}"));
            await branch.Commit();
        }));

        Assert.Equal(2, flight.Max());
    }
}
