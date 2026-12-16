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

/// <summary>What a read costs Postgres, counted in commands.</summary>
public sealed class PostgresReadRoundTripTests
{
    private const int READS = 1000;

    [SkippableFact]
    public async Task Read_ThroughABranch_SendsOneCommand()
    {
        var commands = new List<string>();
        var memory = CommandNotingMemory(commands);
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "post", 0, DateTime.UnixEpoch);
        var seedingBranch = memory.NewBranch();
        await seedingBranch.Save(post);
        await seedingBranch.Commit();
        var branch = memory.NewBranch();
        commands.Clear();
        await branch.Entities<Post>()
            .Entity(post.PostId);

        Assert.Single(commands);
    }

    [SkippableFact]
    public async Task Reads_FromTheFirstToTheThousandth_SendOneCommandEach()
    {
        var commands = new List<string>();
        var memory = CommandNotingMemory(commands);
        // The memory's first answer is about another entity, so it reads no post ahead of the counted ones.
        await memory.Entities<User>()
            .Entity(Guid.NewGuid());
        var commandCounts = new List<int>();
        for (var read = 0; read < READS; read++)
        {
            commands.Clear();
            await memory.Entities<Post>()
                .Entity(Guid.NewGuid());
            commandCounts.Add(commands.Count);
        }

        Assert.Equal(
            Enumerable.Repeat(1, READS),
            commandCounts
        );
    }

    /// <summary>A memory in a fresh schema of the database the environment names, noting each command it sends.</summary>
    private static IMemory CommandNotingMemory(List<string> commands)
    {
        var connection = Environment.GetEnvironmentVariable("APIA_POSTGRES_CONNECTION") ?? string.Empty;
        Skip.If(
            connection.Length == 0,
            "Postgres was not exercised: APIA_POSTGRES_CONNECTION is not set, so no database was available"
        );
        return new DeterminismVerifyingMemory(
            new PostgresMemory(
                DocumentStore.For(options =>
                {
                    options.Connection(connection);
                    options.AutoCreateSchemaObjects = AutoCreate.All;
                    options.DatabaseSchemaName = $"apia_{Guid.NewGuid():N}";
                    options.Schema.For<Post>()
                        .Identity(post => post.PostId);
                    options.Schema.For<User>()
                        .Identity(user => user.UserId);
                    options.Logger(
                        new RoundTripNotingLogger(commands)
                    );
                }),
                new EmptyWarps(),
                new ProcessGuard(
                    new SemaphoreSlim(4, 4)
                ),
                new ExampleBlueprint()
            )
        );
    }
}
