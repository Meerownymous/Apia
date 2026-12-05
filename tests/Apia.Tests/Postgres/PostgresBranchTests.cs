using System.Data;
using Apia.Memory.Branch;
using Apia.Memory.Store;
using Apia.Postgres;
using Apia.Query;
using Apia.Tests.Entities;
using Apia.Tests.Counting;
using Apia.Tests.Identity;
using Marten;
using Marten.Services;
using Npgsql;
using NSubstitute;
using Xunit;

namespace Apia.Tests.Postgres;

/// <summary>The Postgres write path with a session that records what it is told: the transaction it is enlisted in, what it is told, and the turn it commits through.</summary>
public sealed class PostgresBranchTests
{
    [SkippableFact]
    public async Task Commit_TellsItsOwnSession_ToStoreTheSavedEntity()
    {
        var connection = Environment.GetEnvironmentVariable("APIA_POSTGRES_CONNECTION") ?? string.Empty;
        Skip.If(
            connection.Length == 0,
            "Postgres was not exercised: APIA_POSTGRES_CONNECTION is not set, so no database was available");
        var committing = Substitute.For<IDocumentSession>();
        var store = Substitute.For<IDocumentStore>();
        store.LightweightSession().Returns(Substitute.For<IDocumentSession>());
        store.Storage.Database.CreateConnection().Returns(_ => new NpgsqlConnection(connection));
        store.LightweightSession(Arg.Any<SessionOptions>()).Returns(committing);
        var user = new User(Guid.NewGuid(), "Ada");
        var branch = new PostgresBranch(
            store,
            new ExampleIdentities(),
            new EmptyWarps(),
            new ProcessGuard(new SemaphoreSlim(1, 1)),
            new EmptyStores<IDocumentSession>());
        await branch.Save(user);
        await branch.Commit();

        committing.Received().Store(user);
    }

    [SkippableFact]
    public async Task Commit_TellsItsOwnSession_ToDeleteTheRemovedEntity()
    {
        var connection = Environment.GetEnvironmentVariable("APIA_POSTGRES_CONNECTION") ?? string.Empty;
        Skip.If(
            connection.Length == 0,
            "Postgres was not exercised: APIA_POSTGRES_CONNECTION is not set, so no database was available");
        var committing = Substitute.For<IDocumentSession>();
        var store = Substitute.For<IDocumentStore>();
        store.LightweightSession().Returns(Substitute.For<IDocumentSession>());
        store.Storage.Database.CreateConnection().Returns(_ => new NpgsqlConnection(connection));
        store.LightweightSession(Arg.Any<SessionOptions>()).Returns(committing);
        var id = Guid.NewGuid();
        var branch = new PostgresBranch(
            store,
            new ExampleIdentities(),
            new EmptyWarps(),
            new ProcessGuard(new SemaphoreSlim(1, 1)),
            new EmptyStores<IDocumentSession>());
        await branch.Delete<User>(id);
        await branch.Commit();

        committing.Received().Delete<User>(id);
    }

    [SkippableFact]
    public async Task Commit_SavesTheSessionItOpened()
    {
        var connection = Environment.GetEnvironmentVariable("APIA_POSTGRES_CONNECTION") ?? string.Empty;
        Skip.If(
            connection.Length == 0,
            "Postgres was not exercised: APIA_POSTGRES_CONNECTION is not set, so no database was available");
        var committing = Substitute.For<IDocumentSession>();
        var store = Substitute.For<IDocumentStore>();
        store.LightweightSession().Returns(Substitute.For<IDocumentSession>());
        store.Storage.Database.CreateConnection().Returns(_ => new NpgsqlConnection(connection));
        store.LightweightSession(Arg.Any<SessionOptions>()).Returns(committing);
        var branch = new PostgresBranch(
            store,
            new ExampleIdentities(),
            new EmptyWarps(),
            new ProcessGuard(new SemaphoreSlim(1, 1)),
            new EmptyStores<IDocumentSession>());
        await branch.Save(new User(Guid.NewGuid(), "Ada"));
        await branch.Commit();

        await committing.Received().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [SkippableFact]
    public async Task Commit_EnlistsItsSessionInASerializableTransaction()
    {
        var connection = Environment.GetEnvironmentVariable("APIA_POSTGRES_CONNECTION") ?? string.Empty;
        Skip.If(
            connection.Length == 0,
            "Postgres was not exercised: APIA_POSTGRES_CONNECTION is not set, so no database was available");
        var isolations = new List<IsolationLevel>();
        var store = Substitute.For<IDocumentStore>();
        store.LightweightSession().Returns(Substitute.For<IDocumentSession>());
        store.Storage.Database.CreateConnection().Returns(_ => new NpgsqlConnection(connection));
        // Marten declares the enlisted transaction nullable; this session is enlisted in one.
        store.LightweightSession(Arg.Do<SessionOptions>(options => isolations.Add(options.Transaction!.IsolationLevel)))
            .Returns(Substitute.For<IDocumentSession>());
        var branch = new PostgresBranch(
            store,
            new ExampleIdentities(),
            new EmptyWarps(),
            new ProcessGuard(new SemaphoreSlim(1, 1)),
            new EmptyStores<IDocumentSession>());
        await branch.Save(new User(Guid.NewGuid(), "Ada"));
        await branch.Commit();

        Assert.Equal(new[] { IsolationLevel.Serializable }, isolations);
    }

    [SkippableFact]
    public async Task Commit_TellsItsOwnSessionNothing_WhenNothingWasStaged()
    {
        var connection = Environment.GetEnvironmentVariable("APIA_POSTGRES_CONNECTION") ?? string.Empty;
        Skip.If(
            connection.Length == 0,
            "Postgres was not exercised: APIA_POSTGRES_CONNECTION is not set, so no database was available");
        var committing = Substitute.For<IDocumentSession>();
        var store = Substitute.For<IDocumentStore>();
        store.LightweightSession().Returns(Substitute.For<IDocumentSession>());
        store.Storage.Database.CreateConnection().Returns(_ => new NpgsqlConnection(connection));
        store.LightweightSession(Arg.Any<SessionOptions>()).Returns(committing);
        var branch = new PostgresBranch(
            store,
            new ExampleIdentities(),
            new EmptyWarps(),
            new ProcessGuard(new SemaphoreSlim(1, 1)),
            new EmptyStores<IDocumentSession>());
        await branch.Commit();

        committing.DidNotReceive().Store(Arg.Any<User>());
    }

    [SkippableFact]
    public async Task Commit_RunsThroughTheTurnItWasGiven()
    {
        var connection = Environment.GetEnvironmentVariable("APIA_POSTGRES_CONNECTION") ?? string.Empty;
        Skip.If(
            connection.Length == 0,
            "Postgres was not exercised: APIA_POSTGRES_CONNECTION is not set, so no database was available");
        var flight = new List<int>();
        var store = Substitute.For<IDocumentStore>();
        store.LightweightSession().Returns(Substitute.For<IDocumentSession>());
        store.Storage.Database.CreateConnection().Returns(_ => new NpgsqlConnection(connection));
        store.LightweightSession(Arg.Any<SessionOptions>()).Returns(Substitute.For<IDocumentSession>());
        var branch = new PostgresBranch(
            store,
            new ExampleIdentities(),
            new EmptyWarps(),
            new RecordedGuard(new ProcessGuard(new SemaphoreSlim(1, 1)), flight),
            new EmptyStores<IDocumentSession>());
        await branch.Save(new User(Guid.NewGuid(), "Ada"));
        await branch.Commit();

        Assert.Single(flight);
    }

    [SkippableFact]
    public async Task Commit_OpensNoMoreTransactionsAtOnce_ThanTheTurnAdmits()
    {
        var connection = Environment.GetEnvironmentVariable("APIA_POSTGRES_CONNECTION") ?? string.Empty;
        Skip.If(
            connection.Length == 0,
            "Postgres was not exercised: APIA_POSTGRES_CONNECTION is not set, so no database was available");
        var flight = new List<int>();
        var committing = Substitute.For<IDocumentSession>();
        committing.SaveChangesAsync(Arg.Any<CancellationToken>()).Returns(_ => Task.Delay(20));
        var store = Substitute.For<IDocumentStore>();
        store.LightweightSession().Returns(Substitute.For<IDocumentSession>());
        store.Storage.Database.CreateConnection().Returns(_ => new NpgsqlConnection(connection));
        store.LightweightSession(Arg.Any<SessionOptions>()).Returns(committing);
        var branches = new PostgresBranches(
            store,
            new ExampleIdentities(),
            new EmptyWarps(),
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
