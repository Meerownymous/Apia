using Apia.Test.Shared.Databases;
using Apia.Tests.Entities;
using Xunit;

namespace Apia.Tests.Postgres;

/// <summary>Tests of how many commands a read sends to Postgres.</summary>
public sealed class PostgresReadRoundTripTests
{
    [SkippableFact]
    public async Task Read_ThroughABranch_SendsOneCommand()
    {
        var commands = new List<string>();
        var memory = new CommandMemory(new PostgresServer(), commands);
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
        const int READS = 1000;
        var commands = new List<string>();
        var memory = new CommandMemory(new PostgresServer(), commands);
        // The first read is about another entity, so no post is read before the test starts to count.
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
}
