using Apia;
using Apia.Memory.Scope;
using Apia.Query;
using Apia.Test.Shared.Backends;
using Apia.Test.Shared.Seeding;
using SocialNetwork.Discussion;
using SocialNetwork.Discussion.UseCases.Comments.ByPost;
using SocialNetwork.Tests.Backend;
using SocialNetwork.Tests.Scenarios;
using Xunit;

namespace SocialNetwork.Tests.Discussion.UseCases.Comments;

public sealed class CommentsByPostTests
{
    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_ListsTheCommentsOnThePost_OldestFirst(IFreshMemories memories)
    {
        var discussion = new ScopedMemory(memories.Memory(), new EmptyWarps(), new DiscussionScopes());
        var noon = new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);
        var postId = Guid.NewGuid();
        await new Scenario(
            new GreetingPost(
                postId,
                new BelongingComment(
                    "second",
                    noon.AddMinutes(2)
                ),
                new BelongingComment(
                    "first",
                    noon.AddMinutes(1)
                )
            ),
            new GreetingPost(
                Guid.NewGuid(),
                new BelongingComment("elsewhere", noon)
            )
        ).Plant(discussion);

        Assert.Equal(
            ["first", "second"],
            await new CommentsByPost(discussion.Recall())
                .Run(new(postId))
                .Match(comments => comments.Select(comment => comment.Text), _ => [])
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_AnswersNoSuchPost_WhenThereIsNone(IFreshMemories memories) =>
        Assert.True(
            await new CommentsByPost(
                new ScopedMemory(memories.Memory(), new EmptyWarps(), new DiscussionScopes())
                    .Recall()
            ).Run(new(Guid.NewGuid()))
                .Match(_ => false, noSuchPost => true)
        );
}
