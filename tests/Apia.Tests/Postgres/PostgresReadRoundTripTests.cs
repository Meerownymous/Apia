using Apia.Memory;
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

/// <summary>What a read through a branch costs Postgres, counted in round trips.</summary>
public sealed class PostgresReadRoundTripTests
{
    [SkippableFact]
    public async Task Read_ThroughABranch_SendsOneCommand()
    {
        var connection = Environment.GetEnvironmentVariable("APIA_POSTGRES_CONNECTION") ?? string.Empty;
        Skip.If(
            connection.Length == 0,
            "Postgres was not exercised: APIA_POSTGRES_CONNECTION is not set, so no database was available"
        );
        var statements = new List<string>();
        var memory = new DeterminismVerifyingMemory(
            new PostgresMemory(
                DocumentStore.For(options =>
                {
                    options.Connection(connection);
                    options.AutoCreateSchemaObjects = AutoCreate.All;
                    options.DatabaseSchemaName = $"apia_{Guid.NewGuid():N}";
                    options.Schema.For<Post>()
                        .Identity(post => post.PostId);
                    options.Logger(
                        new RoundTripNotingLogger(statements)
                    );
                }),
                new EmptyWarps(),
                new ProcessGuard(
                    new SemaphoreSlim(4, 4)
                ),
                new ExampleBlueprint()
            )
        );
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "post", 0, DateTime.UnixEpoch);
        var seedingBranch = memory.Branches()
            .Branch();
        await seedingBranch.Save(post);
        await seedingBranch.Commit();
        var branch = memory.Branches()
            .Branch();
        statements.Clear();
        await branch.Entity<Post>(post.PostId);

        Assert.Single(statements);
    }
}
