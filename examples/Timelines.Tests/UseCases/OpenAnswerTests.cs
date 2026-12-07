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
    public async Task ThenCommit_GivesTheAnswer_OnceTheBranchIsCommitted(IFreshMemories memories) =>
        Assert.Equal(
            "answered",
            await new OpenAnswer<string, string>(success => success, _ => "stale")
                .ThenCommit(
                    memories.Memory()
                        .Branches()
                        .Branch(),
                    "answered"
                )
        );

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task ThenCommit_GivesTheStaleOutcome_WhenAReadOfTheBranchHasMoved(IFreshMemories memories)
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
            await new OpenAnswer<string, string>(success => success, _ => "stale")
                .ThenCommit(branch, "answered")
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Require_AnswersWithTheRefusal_WhereTheRequirementFails(IFreshMemories memories) =>
        Assert.Equal(
            "refused",
            await new OpenAnswer<string, string>(success => success, _ => "stale")
                .Require(false, () => "refused")
                .ThenCommit(
                    memories.Memory()
                        .Branches()
                        .Branch(),
                    "answered"
                )
        );

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Require_LeavesTheAnswer_WhereTheRequirementHolds(IFreshMemories memories) =>
        Assert.Equal(
            "answered",
            await new OpenAnswer<string, string>(success => success, _ => "stale")
                .Require(true, () => "refused")
                .ThenCommit(
                    memories.Memory()
                        .Branches()
                        .Branch(),
                    "answered"
                )
        );

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task ThenSave_SavesTheEntity_WhereNothingIsRefused(IFreshMemories memories)
    {
        var memory = memories.Memory();
        await new OpenAnswer<Timeline, string>(_ => "saved", _ => "stale")
            .ThenSave(
                memory.Branches()
                    .Branch(),
                new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel")
            );

        Assert.Single(
            await memory.All<Timeline>()
                .ToListAsync()
        );
    }
}
