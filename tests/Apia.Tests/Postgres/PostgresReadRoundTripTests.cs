using Apia.Memory.Store;
using Apia.Postgres;
using Apia.Query;
using Apia.Tests.Counting;
using Apia.Tests.Entities;
using Apia.Tests.Identity;
using JasperFx;
using Marten;
using Xunit;

namespace Apia.Tests.Postgres;

/// <summary>
/// What a read through a branch costs Postgres in round trips. A branch reads the entity and the version
/// it is stored at, so that its commit can tell whether it changed underneath, and both come back in one
/// query. The cost is counted in commands sent, because a read on another machine takes another number
/// of milliseconds and the same number of round trips.
/// </summary>
public sealed class PostgresReadRoundTripTests
{
    [SkippableFact]
    public async Task Read_ThroughABranch_SendsOneCommand()
    {
        var connection = Environment.GetEnvironmentVariable("APIA_POSTGRES_CONNECTION") ?? string.Empty;
        Skip.If(
            connection.Length == 0,
            "Postgres was not exercised: APIA_POSTGRES_CONNECTION is not set, so no database was available");
        var executed = new List<string>();
        var memory = new PostgresMemory(
            DocumentStore.For(options =>
            {
                options.Connection(connection);
                options.AutoCreateSchemaObjects = AutoCreate.All;
                options.DatabaseSchemaName = $"apia_{Guid.NewGuid():N}";
                options.Schema.For<Post>().Identity(post => post.PostId);
                options.Logger(new RecordedCommands(executed));
            }),
            new ExampleIdentities(),
            new EmptyOverrides(),
            new ProcessGuard(new SemaphoreSlim(4, 4)));
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "post", 0, DateTime.UnixEpoch);
        var seeding = memory.Branches().Branch();
        await seeding.Save(post);
        await seeding.Commit();
        var branch = memory.Branches().Branch();
        executed.Clear();
        await branch.Recall().Vault<Post>().Entity(post.PostId);

        Assert.Single(executed);
    }
}
