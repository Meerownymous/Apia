using Apia.Memory.Blueprint;
using Apia.Test.Shared.Theories;
using Apia.Tests.Backend;
using Apia.Tests.Entities;
using Apia.Tests.Query;
using Xunit;

namespace Apia.Tests.Contract;

/// <summary>What a theory memory of every backend promises.</summary>
public sealed class TheoryMemoryTests
{
    [SkippableTheory]
    [ClassData(typeof(TheoryMemoryBundle))]
    public async Task Memory_HoldsWhatABranchCommits(ITheoryMemory backend)
    {
        var memory = new EntityBlueprint<User>(user => user.UserId)
            .In(backend);
        var ada = new User(Guid.NewGuid(), "Ada");
        var branch = memory.NewBranch();
        await branch.Save(ada);
        await branch.Commit();

        Assert.Equal(
            ada,
            await memory.Entities<User>()
                .Entity(ada.UserId)
                .Match(found => found, _ => throw new InvalidOperationException("NotFound"))
        );
    }

    [SkippableTheory]
    [ClassData(typeof(DurableTheoryMemoryBundle))]
    public async Task Memory_HoldsWhatAnEarlierMemoryAtItsLocationCommitted(ITheoryMemory backend)
    {
        var blueprint = new EntityBlueprint<User>(user => user.UserId);
        var ada = new User(Guid.NewGuid(), "Ada");
        var branch = blueprint.In(backend)
            .NewBranch();
        await branch.Save(ada);
        await branch.Commit();

        Assert.Equal(
            ada,
            await blueprint.In(backend)
                .Entities<User>()
                .Entity(ada.UserId)
                .Match(found => found, _ => throw new InvalidOperationException("NotFound"))
        );
    }

    [SkippableTheory]
    [ClassData(typeof(WarpedTheoryMemoryBundle))]
    public async Task Memory_AnswersThroughTheWarpsOfItsTheoryMemory(ITheoryMemory backend) =>
        Assert.Equal(
            7,
            await new EntityBlueprint<Post>(post => post.PostId)
                .In(backend)
                .Recall()
                .Projection(
                    new PostCountQuery(Guid.NewGuid())
                )
        );
}
