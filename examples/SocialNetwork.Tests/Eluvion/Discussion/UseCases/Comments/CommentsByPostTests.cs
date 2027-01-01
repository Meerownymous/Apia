using Apia;
using Apia.Test.Shared.Backends;
using Apia.Test.Shared.Planting;
using Eluvion.Refusal;
using Eluvion.UseCase;
using SocialNetwork.Eluvion.Discussion.UseCases.Comments.ByPost;
using SocialNetwork.Tests.Memory;
using SocialNetwork.Tests.Scenarios;
using Xunit;

namespace SocialNetwork.Tests.Eluvion.Discussion.UseCases.Comments;

public sealed class CommentsByPostTests
{
    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Yield_ListsTheCommentsOnThePost_OldestFirst(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var postId = Guid.NewGuid();
        await new Scenario(
            new GreetingPost(
                postId,
                new BelongingComment("second", new DateTime(2026, 1, 2, 12, 1, 0, DateTimeKind.Utc)),
                new BelongingComment("first", new DateTime(2026, 1, 1, 12, 1, 0, DateTimeKind.Utc))
            ),
            new GreetingPost(
                Guid.NewGuid(),
                new BelongingComment("elsewhere", new DateTime(2026, 1, 1, 12, 1, 0, DateTimeKind.Utc))
            )
        ).Plant(memory);

        Assert.Equal(
            ["first", "second"],
            (
                await new CommentsByPost(memory.Recall())
                    .Yield(new(Guid.NewGuid(), postId))
            ).Match(comments => comments.Select(comment => comment.Text), _ => [])
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Yield_AnswersNoSuch_WhenThereIsNoPost(IFreshMemories memories)
    {
        var postId = Guid.NewGuid();

        Assert.Equal<object>(
            new NoSuch<Guid>(postId),
            (
                await new CommentsByPost(
                    memories.Memory()
                        .Recall()
                ).Yield(new(Guid.NewGuid(), postId))
            ).Value
        );
    }
}
