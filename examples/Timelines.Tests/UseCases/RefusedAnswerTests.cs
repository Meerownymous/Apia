using Apia;
using Timelines.Tests.Backend;
using Timelines.UseCases;
using Timelines.UseCases.Timelines;
using Xunit;

namespace Timelines.Tests.UseCases;

public sealed class RefusedAnswerTests
{
    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Require_KeepsTheFirstRefusal(IFreshMemories memories) =>
        Assert.Equal(
            "first",
            await new RefusedAnswer<string>("first")
                .Require(false, () => "second")
                .ThenCommit(
                    memories.Memory()
                        .Branches()
                        .Branch(),
                    "answered"
                )
        );

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task ThenCommit_LeavesTheBranchUncommitted(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var branch = memory.Branches()
            .Branch();
        await branch.Save(
            new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel")
        );
        await new RefusedAnswer<string>("refused")
            .ThenCommit(branch, "answered");

        Assert.Empty(
            await memory.All<Timeline>()
                .ToListAsync()
        );
    }
}
