using Apia;
using Timelines.Tests.Backend;
using Timelines.UseCases;
using Timelines.UseCases.Timelines;
using Xunit;

namespace Timelines.Tests.UseCases;

public sealed class CommitOrStaleTests
{
    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Of_GivesTheAnswer_OnceTheBranchIsCommitted(IFreshMemories memories) =>
        Assert.Equal(
            "answered",
            await new CommitOrStale<string>(_ => "stale")
                .Of(
                    memories.Memory()
                        .Branches()
                        .Branch(),
                    "answered"
                )
        );

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Of_GivesTheStaleOutcome_WhenAReadOfTheBranchHasMoved(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var travel = new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel");
        var branch = memory.Branches()
            .Branch();
        await branch.Entity<Timeline>(travel.TimelineId);
        var overtaking = memory.Branches()
            .Branch();
        await overtaking.Save(travel);
        await overtaking.Commit();
        await branch.Save(travel with { Title = "Read before" });

        Assert.Equal(
            "stale",
            await new CommitOrStale<string>(_ => "stale")
                .Of(branch, "answered")
        );
    }
}
