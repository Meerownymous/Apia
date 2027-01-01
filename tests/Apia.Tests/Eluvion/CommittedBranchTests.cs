using Apia.Eluvion;
using Apia.Memory.Store;
using Apia.Query;
using Apia.Ram;
using Apia.Test.Shared;
using Apia.Test.Shared.Planting;
using Apia.Tests.Backend;
using Apia.Tests.Entities;
using Apia.Tests.Identity;
using Apia.Tests.Planting;
using Eluvion.Craft;
using Eluvion.Refusal;
using Eluvion.Seed;
using OneOf;
using Xunit;

namespace Apia.Tests.Eluvion;

public sealed class CommittedBranchTests
{
    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Yield_WritesTheBranch(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var user = new User(Guid.NewGuid(), "Ada");
        var branch = memory.NewBranch();
        await branch.Save(user);
        await new CommittedBranch<string>(branch, "too late")
            .Yield("saved");

        Assert.Equal(
            user,
            await AssertMemory.Finds(() =>
                memory.Entities<User>()
                    .Entity(user.UserId)
            )
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Yield_AnswersTheReason_WhereAnEntityChangedMeanwhile(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "first", 0, DateTime.UnixEpoch);
        await new PlantableEntity<Post>(post)
            .Plant(memory);
        var branch = memory.NewBranch();
        await new OutrunPost(memory, post)
            .Stage(branch);

        Assert.Equal(
            "too late",
            await new CommittedBranch<string>(branch, "too late")
                .Yield("saved")
                .Match(value => value, conflict => conflict.Content())
        );
    }

    [Fact]
    public async Task Yield_KeepsTheValue()
    {
        Assert.Equal(
            "saved",
            await new CommittedBranch<string>(
                new RamMemory(new ExampleBlueprint())
                    .NewBranch(),
                "too late"
            ).Yield("saved")
                .Match(value => value, conflict => conflict.Content())
        );
    }

    [Fact]
    public async Task Yield_LeavesTheConflictToAChainWithRefusals()
    {
        var memory = new RamMemory(new ExampleBlueprint());
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "first", 0, DateTime.UnixEpoch);
        await new PlantableEntity<Post>(post)
            .Plant(memory);
        var branch = memory.NewBranch();
        await new OutrunPost(memory, post)
            .Stage(branch);

        Assert.Equal(
            "too late",
            await new AsSeed<string>("saved")
                .VerifiedAgainst(
                    new ConditionalCraft<string, OneOf<string, NotFound, None, Conflict>>(_ => false, _ => new NotFound(post.PostId))
                ).CraftOrElse(new CommittedBranch<string>(branch, "too late"), (_, conflict) => conflict)
                .Settled()
                .Yield()
                .Match(
                    value => value,
                    missing => $"{missing}",
                    none => $"{none}",
                    conflict => conflict.Content()
                )
        );
    }
}
