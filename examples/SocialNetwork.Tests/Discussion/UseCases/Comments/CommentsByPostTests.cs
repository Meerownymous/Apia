using Apia;
using Apia.Test.Shared.Backends;
using Apia.Test.Shared.Planting;
using SocialNetwork.Discussion;
using SocialNetwork.Discussion.UseCases.Comments;
using SocialNetwork.Discussion.UseCases.Comments.ByPost;
using SocialNetwork.Discussion.UseCases.Posts;
using SocialNetwork.Tests.Memory;
using SocialNetwork.Tests.Scenarios;
using Xunit;

namespace SocialNetwork.Tests.Discussion.UseCases.Comments;

public sealed class CommentsByPostTests
{
    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_ListsTheCommentsOnThePost_OldestFirst(IFreshMemories memories)
    {
        var memory = memories.Memory();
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
        ).Plant(memory);

        Assert.Equal(
            ["first", "second"],
            await memory.ScopedUseCase(
                wish => wish.MemberId,
                discussion => new CommentsByPost(discussion.Recall())
            ).Run(new(Guid.NewGuid(), postId))
                .Match(comments => comments.Select(comment => comment.Text), _ => [])
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_ListsTheCommentWithItsAuthorAndItsTime(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var noon = new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);
        var postId = Guid.NewGuid();
        var graceId = Guid.NewGuid();
        await new Scenario(
            new GreetingPost(postId),
            new PlantableEntity<Comment>(new(Guid.NewGuid(), postId, graceId, "Welcome", noon))
        ).Plant(memory);

        Assert.Equal(
            [new CommentsByPost.WrittenComment(graceId, "Welcome", noon)],
            await memory.ScopedUseCase(
                wish => wish.MemberId,
                discussion => new CommentsByPost(discussion.Recall())
            ).Run(new(Guid.NewGuid(), postId))
                .Match(comments => comments, _ => [])
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_AnswersNoSuchPost_WhenThereIsNone(IFreshMemories memories) =>
        Assert.True(
            await memories.Memory()
                .ScopedUseCase(
                    wish => wish.MemberId,
                    discussion => new CommentsByPost(discussion.Recall())
                ).Run(new(Guid.NewGuid(), Guid.NewGuid()))
                .Match(_ => false, noSuchPost => true)
        );

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_AnswersNoSuchPost_WhenThePostIsForTheFollowersOfAnAuthorTheMemberDoesNotFollow(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var postId = Guid.NewGuid();
        await new GreetingPost(
            postId,
            Guid.NewGuid(),
            Audience.Followers,
            new BelongingComment(
                "among followers",
                new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc)
            )
        ).Plant(memory);

        Assert.True(
            await memory.ScopedUseCase(
                wish => wish.MemberId,
                discussion => new CommentsByPost(discussion.Recall())
            ).Run(new(Guid.NewGuid(), postId))
                .Match(_ => false, noSuchPost => true)
        );
    }
}
