using Apia.Eluvion;
using Apia.Memory.Store;
using Apia.Query;
using Apia.Ram;
using Apia.Test.Shared.Seeding;
using Apia.Tests.Backend;
using Apia.Tests.Entities;
using Apia.Tests.Identity;
using Apia.Tests.Seeding;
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
        await new CommittedBranch<string>(branch)
            .Yield("saved");

        Assert.Equal(
            user,
            await memory.Entities<User>()
                .EntityOrThrow(user.UserId)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Yield_AnswersConflict_WhereAnEntityChangedMeanwhile(IFreshMemories memories)
    {
        var memory = memories.Memory(new EmptyWarps());
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "first", 0, DateTime.UnixEpoch);
        await new Seed<Post>(post)
            .Plant(memory);
        var branch = memory.NewBranch();
        await new OutrunPost(memory, post)
            .Stage(branch);

        Assert.True(
            await new CommittedBranch<string>(branch)
                .Yield("saved")
                .Match(_ => false, conflict => true)
        );
    }

    [Fact]
    public async Task Yield_KeepsTheValue()
    {
        Assert.Equal(
            "saved",
            await new CommittedBranch<string>(
                new RamMemory(new ExampleBlueprint())
                    .NewBranch()
            ).Yield("saved")
                .Match(value => value, conflict => $"{conflict}")
        );
    }

    [Fact]
    public async Task Yield_AnswersConflictBesideARefusal()
    {
        var memory = new RamMemory(new ExampleBlueprint());
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "first", 0, DateTime.UnixEpoch);
        await new Seed<Post>(post)
            .Plant(memory);
        var branch = memory.NewBranch();
        await new OutrunPost(memory, post)
            .Stage(branch);

        Assert.True(
            await new CommittedBranch<string, NotFound>(branch)
                .Yield("saved")
                .Match(_ => false, _ => false, conflict => true)
        );
    }

    [Fact]
    public async Task Yield_KeepsTheValueBesideARefusal()
    {
        Assert.Equal(
            "saved",
            await new CommittedBranch<string, NotFound>(
                new RamMemory(new ExampleBlueprint())
                    .NewBranch()
            ).Yield("saved")
                .Match(value => value, missing => $"{missing}", conflict => $"{conflict}")
        );
    }

    [Fact]
    public async Task Yield_AnswersConflictBesideTwoRefusals()
    {
        var memory = new RamMemory(new ExampleBlueprint());
        var post = new Post(Guid.NewGuid(), Guid.NewGuid(), "first", 0, DateTime.UnixEpoch);
        await new Seed<Post>(post)
            .Plant(memory);
        var branch = memory.NewBranch();
        await new OutrunPost(memory, post)
            .Stage(branch);

        Assert.True(
            await new CommittedBranch<string, NotFound, None>(branch)
                .Yield("saved")
                .Match(_ => false, _ => false, _ => false, conflict => true)
        );
    }

    [Fact]
    public async Task Yield_KeepsTheValueBesideTwoRefusals()
    {
        Assert.Equal(
            "saved",
            await new CommittedBranch<string, NotFound, None>(
                new RamMemory(new ExampleBlueprint())
                    .NewBranch()
            ).Yield("saved")
                .Match(value => value, missing => $"{missing}", none => $"{none}", conflict => $"{conflict}")
        );
    }
}
