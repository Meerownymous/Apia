using Apia;
using Apia.Seeding;
using Timelines.Tests.Backend;
using Timelines.Tests.Scenarios;
using Timelines.UseCases.Tags;
using Timelines.UseCases.Timelines;
using Xunit;

namespace Timelines.Tests.UseCases.Tags;

public sealed class TagsOfPostsDeletionTests
{
    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Stage_RemovesTheTagsOfThePosts(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var gone = Guid.NewGuid();
        await new Seed<Timeline>(
            new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel"),
            new PostOfTimeline(
                gone,
                "gone",
                new LabelsOfPost("gone")
            ),
            new PostOfTimeline(
                "kept",
                new LabelsOfPost("kept")
            )
        )
            .Plant(memory);
        var branch = memory.Branches()
            .Branch();
        await new TagsOfPostsDeletion([gone])
            .Stage(branch);
        await branch.Commit();

        Assert.Equal(
            [],
            await memory.Matching<Tag>(tag => tag.Label == "gone")
                .Select(tag => tag.Label)
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(Backends))]
    public async Task Stage_KeepsTheTagsOfOtherPosts(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var gone = Guid.NewGuid();
        await new Seed<Timeline>(
            new Timeline(Guid.NewGuid(), Guid.NewGuid(), "Travel"),
            new PostOfTimeline(
                gone,
                "gone",
                new LabelsOfPost("gone")
            ),
            new PostOfTimeline(
                "kept",
                new LabelsOfPost("kept")
            )
        )
            .Plant(memory);
        var branch = memory.Branches()
            .Branch();
        await new TagsOfPostsDeletion([gone])
            .Stage(branch);
        await branch.Commit();

        Assert.Equal(
            ["kept"],
            await memory.Matching<Tag>(tag => tag.Label == "kept")
                .Select(tag => tag.Label)
                .ToListAsync()
        );
    }
}
