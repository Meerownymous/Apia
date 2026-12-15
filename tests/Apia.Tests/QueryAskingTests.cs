using Apia.Memory;
using Apia.Query;
using Apia.Ram;
using Apia.Tests.Entities;
using Apia.Tests.Identity;
using Apia.Tests.Query;
using Xunit;

namespace Apia.Tests;

public sealed class QueryAskingTests
{
    [Fact]
    public async Task Aggregate_GivesWhatTheBranchHolds()
    {
        var branch = new DeterminismVerifyingMemory(
            new RamMemory(new ExampleBlueprint())
        ).NewBranch();
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "staged", 0, DateTime.UnixEpoch);
        await branch.Save(post);

        Assert.Equal(
            [post],
            await branch.Recall()
                .Aggregate(new AllPostsQuery())
                .ToListAsync()
        );
    }

    [Fact]
    public async Task Projection_CountsWhatTheBranchHolds()
    {
        var branch = new DeterminismVerifyingMemory(
            new RamMemory(new ExampleBlueprint())
        ).NewBranch();
        var author = Guid.NewGuid();
        await branch.Save(
            new Post(Guid.NewGuid(), author, "staged", 0, DateTime.UnixEpoch)
        );

        Assert.Equal(
            1,
            await branch.Recall()
                .Projection(
                    new PostCountQuery(author)
                )
        );
    }

    [Fact]
    public async Task Aggregate_GivesNothingOfAnEmptyMemory() =>
        Assert.Empty(
            await new DeterminismVerifyingMemory(
                new RamMemory(new ExampleBlueprint())
            ).Recall()
                .Aggregate(new AllPostsQuery())
                .ToListAsync()
        );

    [Fact]
    public async Task Projection_CountsNothingInAnEmptyMemory() =>
        Assert.Equal(
            0,
            await new DeterminismVerifyingMemory(
                new RamMemory(new ExampleBlueprint())
            ).Recall()
                .Projection(
                    new PostCountQuery(Guid.NewGuid())
                )
        );
}
