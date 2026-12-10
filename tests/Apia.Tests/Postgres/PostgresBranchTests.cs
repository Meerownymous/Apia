using Apia.Blobs;
using Apia.Memory.Store;
using Apia.Postgres;
using Apia.Query;
using Apia.Ram;
using Apia.Tests.Counting;
using Apia.Tests.Entities;
using Apia.Tests.Identity;
using JasperFx;
using Marten;
using Xunit;

namespace Apia.Tests.Postgres;

/// <summary>The turn a Postgres commit takes, on a real database.</summary>
public sealed class PostgresBranchTests
{
    [SkippableFact]
    public async Task Commit_RunsThroughTheTurnItWasGiven()
    {
        var connection = Environment.GetEnvironmentVariable("APIA_POSTGRES_CONNECTION") ?? string.Empty;
        Skip.If(
            connection.Length == 0,
            "Postgres was not exercised: APIA_POSTGRES_CONNECTION is not set, so no database was available"
        );
        var flight = new List<int>();
        var branch = new PostgresBranch(
            DocumentStore.For(options =>
            {
                options.Connection(connection);
                options.AutoCreateSchemaObjects = AutoCreate.All;
                options.DatabaseSchemaName = $"apia_{Guid.NewGuid():N}";
                options.Schema.For<User>()
                    .Identity(user => user.UserId);
            }),
            new ExampleIdentities(),
            new EmptyWarps(),
            new EmptyBlobs(),
            new RamContents(),
            new RecordedGuard(
                new ProcessGuard(
                    new SemaphoreSlim(1, 1)
                ),
                flight
            ),
            new EmptyStores<IDocumentSession>()
        );
        await branch.Save(
            new User(Guid.NewGuid(), "Ada")
        );
        await branch.Commit();

        Assert.Single(flight);
    }

    [SkippableFact]
    public async Task Commit_OpensNoMoreTransactionsAtOnce_ThanTheTurnAdmits()
    {
        var connection = Environment.GetEnvironmentVariable("APIA_POSTGRES_CONNECTION") ?? string.Empty;
        Skip.If(
            connection.Length == 0,
            "Postgres was not exercised: APIA_POSTGRES_CONNECTION is not set, so no database was available"
        );
        var flight = new List<int>();
        var branches = new PostgresBranches(
            DocumentStore.For(options =>
            {
                options.Connection(connection);
                options.AutoCreateSchemaObjects = AutoCreate.All;
                options.DatabaseSchemaName = $"apia_{Guid.NewGuid():N}";
                options.Schema.For<User>()
                    .Identity(user => user.UserId);
            }),
            new ExampleIdentities(),
            new EmptyWarps(),
            new EmptyBlobs(),
            new RamContents(),
            new RecordedGuard(
                new ProcessGuard(
                    new SemaphoreSlim(2, 2)
                ),
                flight
            ),
            new EmptyStores<IDocumentSession>()
        );
        await Task.WhenAll(
            Enumerable.Range(0, 16)
                .Select(async index =>
                {
                    var branch = branches.Branch();
                    await branch.Save(
                        new User(Guid.NewGuid(), $"user-{index}")
                    );
                    await branch.Commit();
                })
        );

        Assert.Equal(2, flight.Max());
    }

    [SkippableFact]
    public async Task Commit_CreatesTheTablesItNeeds_WhenTheTurnIsAsWideAsThePool()
    {
        var connection = Environment.GetEnvironmentVariable("APIA_POSTGRES_CONNECTION") ?? string.Empty;
        Skip.If(
            connection.Length == 0,
            "Postgres was not exercised: APIA_POSTGRES_CONNECTION is not set, so no database was available"
        );
        var branches = new PostgresBranches(
            DocumentStore.For(options =>
            {
                options.Connection(
                    $"{connection};Maximum Pool Size=2;Timeout=3;Connection Idle Lifetime=1;Connection Pruning Interval=1"
                );
                options.DatabaseSchemaName = $"apia_{Guid.NewGuid():N}";
                options.Schema.For<User>()
                    .Identity(user => user.UserId);
            }),
            new ExampleIdentities(),
            new EmptyWarps(),
            new EmptyBlobs(),
            new RamContents(),
            new ProcessGuard(
                new SemaphoreSlim(2, 2)
            ),
            new EmptyStores<IDocumentSession>()
        );

        Assert.Equal(
            16,
            (
                await Task.WhenAll(
                    Enumerable.Range(0, 16)
                        .Select(async index =>
                        {
                            var branch = branches.Branch();
                            await branch.Save(
                                new User(Guid.NewGuid(), $"user-{index}")
                            );
                            return await branch.Commit();
                        })
                )
            )
                .Count(outcome => outcome.Match(_ => true, _ => false))
        );
    }
}
