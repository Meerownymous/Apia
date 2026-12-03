using System.Data;
using Apia.Memory.Branch;
using Apia.Postgres;
using Apia.Query;
using Apia.Tests.Entities;
using Apia.Tests.Identity;
using Marten;
using NSubstitute;
using Xunit;

namespace Apia.Tests.Postgres;

/// <summary>
/// The Postgres write path, guarded without a database. A save and a delete once built a value carrying
/// the call and never invoked it, so the session never heard of the change and the commit flushed
/// nothing. These tests ask the session what it was actually told, and they ask the serializable session
/// the commit opens for itself rather than the one the branch reads through: that the write lands there
/// is what puts it in the same transaction as the comparison before it.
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
        var user = new User(Guid.NewGuid(), "Miro");
        var branch = new PostgresBranch(store, new ExampleIdentities(), new NoOverrides(), Substitute.For<IBranches>());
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
        var branch = new PostgresBranch(store, new ExampleIdentities(), new NoOverrides(), Substitute.For<IBranches>());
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
        var branch = new PostgresBranch(store, new ExampleIdentities(), new NoOverrides(), Substitute.For<IBranches>());
        await branch.Save(new User(Guid.NewGuid(), "Miro"));
        await branch.Commit();

        await committing.Received().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Commit_OpensASerializableSession()
    {
        var store = Substitute.For<IDocumentStore>();
        store.LightweightSession().Returns(Substitute.For<IDocumentSession>());
        store.LightweightSession(IsolationLevel.Serializable).Returns(Substitute.For<IDocumentSession>());
        var branch = new PostgresBranch(store, new ExampleIdentities(), new NoOverrides(), Substitute.For<IBranches>());
        await branch.Save(new User(Guid.NewGuid(), "Miro"));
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
        var branch = new PostgresBranch(store, new ExampleIdentities(), new NoOverrides(), Substitute.For<IBranches>());
        await branch.Commit();

        committing.DidNotReceive().Store(Arg.Any<User>());
    }
}
