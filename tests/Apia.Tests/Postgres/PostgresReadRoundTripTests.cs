using Apia.Test.Shared;
using Apia.Test.Shared.Databases;
using Apia.Tests.Entities;
using Xunit;

namespace Apia.Tests.Postgres;

public sealed class PostgresReadRoundTripTests
{
    [SkippableFact]
    public async Task Read_ThroughABranch_SendsOneCommand()
    {
        var commands = new List<string>();
        var memory = new CommandMemory(new PostgresServer(), commands);
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "post", 0, DateTime.UnixEpoch);
        var plantingBranch = memory.NewBranch();
        await plantingBranch.Save(post);
        await AssertBranch.Commits(() => plantingBranch.Commit());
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
