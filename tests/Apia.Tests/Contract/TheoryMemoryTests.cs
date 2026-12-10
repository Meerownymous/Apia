using Apia.Composition;
using Apia.Identity;
using Apia.Memory;
using Apia.Test.Shared.Theories;
using Apia.Tests.Backend;
using Apia.Tests.Entities;
using Apia.Tests.Query;
using Xunit;

namespace Apia.Tests.Contract;

/// <summary>What a blueprint built in a backend promises on every backend.</summary>
public sealed class TheoryMemoryTests
{
    [SkippableTheory]
    [ClassData(typeof(TheoryMemoryBundle))]
    public async Task Memory_HoldsWhatABranchCommits(ITheoryMemory backend)
    {
        var memory = new Blueprint(
            new IdentityFor<User>(user => user.UserId)
        )
            .In(backend);
        var ada = new User(Guid.NewGuid(), "Ada");
        var branch = memory.Branches()
            .Branch();
        await branch.Save(ada);
        await branch.Commit();

        Assert.Equal(
            ada,
            await memory.Entity<User>(ada.UserId)
                .Match(found => found, _ => throw new InvalidOperationException("NotFound"))
        );
    }

    [SkippableTheory]
    [ClassData(typeof(DurableTheoryMemoryBundle))]
    public async Task Memory_HoldsWhatAnEarlierMemoryAtItsLocationCommitted(ITheoryMemory backend)
    {
        var blueprint = new Blueprint(
            new IdentityFor<User>(user => user.UserId)
        );
        var ada = new User(Guid.NewGuid(), "Ada");
        var branch = blueprint.In(backend)
            .Branches()
            .Branch();
        await branch.Save(ada);
        await branch.Commit();

        Assert.Equal(
            ada,
            await blueprint.In(backend)
                .Entity<User>(ada.UserId)
                .Match(found => found, _ => throw new InvalidOperationException("NotFound"))
        );
    }

    [SkippableTheory]
    [ClassData(typeof(WarpedTheoryMemoryBundle))]
    public async Task Memory_AnswersThroughTheWarpsOfItsTheoryMemory(ITheoryMemory backend) =>
        Assert.Equal(
            7,
            await new Blueprint(
                new IdentityFor<Post>(post => post.PostId)
            )
                .In(backend)
                .Projection(
                    new PostCountQuery(Guid.NewGuid())
                )
        );
}
