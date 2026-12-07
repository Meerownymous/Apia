using Apia;
using Timelines.Tests.Backend;
using Timelines.UseCases;
using Timelines.UseCases.Timelines;
using Xunit;

namespace Timelines.Tests.UseCases;

public sealed class OpenAnswerTests
{
    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task ElseCommit_GivesTheAnswer_OnceTheBranchIsCommitted(IFreshMemories memories) =>
        Assert.Equal(
            "answered",
            await new OpenAnswer<string>(_ => "stale")
                .ElseCommit(
                    memories.Memory()
                        .Branches()
                        .Branch(),
                    "answered"
                )
        );

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task ElseCommit_GivesTheStaleOutcome_WhenAReadOfTheBranchHasMoved(IFreshMemories memories)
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
            await new OpenAnswer<string>(_ => "stale")
                .ElseCommit(branch, "answered")
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task When_AnswersWithTheRefusal_WhereItApplies(IFreshMemories memories) =>
        Assert.Equal(
            "refused",
            await new OpenAnswer<string>(_ => "stale")
                .When(true, () => "refused")
                .ElseCommit(
                    memories.Memory()
                        .Branches()
                        .Branch(),
                    "answered"
                )
        );

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task When_LeavesTheAnswer_WhereItDoesNotApply(IFreshMemories memories) =>
        Assert.Equal(
            "answered",
            await new OpenAnswer<string>(_ => "stale")
                .When(false, () => "refused")
                .ElseCommit(
                    memories.Memory()
                        .Branches()
                        .Branch(),
                    "answered"
                )
        );
}
