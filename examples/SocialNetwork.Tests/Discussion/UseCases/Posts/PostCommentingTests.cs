using Apia;
using Apia.Query;
using Apia.Test.Shared.Backends;
using SocialNetwork.Discussion;
using SocialNetwork.Discussion.UseCases.Comments;
using SocialNetwork.Discussion.UseCases.Posts;
using SocialNetwork.Discussion.UseCases.Posts.Commenting;
using SocialNetwork.Tests.Backend;
using SocialNetwork.Tests.Scenarios;
using Xunit;

namespace SocialNetwork.Tests.Discussion.UseCases.Posts;

public sealed class PostCommentingTests
{
    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_PutsTheCommentOfTheMemberUnderThePost(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var noon = new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);
        var postId = Guid.NewGuid();
        var graceId = Guid.NewGuid();
        await new GreetingPost(postId)
            .Plant(memory);
        await memory.ScopedUseCase(
            new EmptyWarps(),
            wish => wish.AuthorId,
            discussion => new PostCommenting(discussion.Memorizing(), () => noon)
        ).Run(new(graceId, postId, "Welcome"));

        Assert.Equal(
            [(postId, graceId, "Welcome", noon)],
            await memory.Entities<Comment>()
                .All()
                .Select(comment => (comment.PostId, comment.AuthorId, comment.Text, comment.CommentedAt))
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_AnswersNoSuchPost_WhenThereIsNone(IFreshMemories memories) =>
        Assert.True(
            await memories.Memory()
                .ScopedUseCase(
                    new EmptyWarps(),
                    wish => wish.AuthorId,
                    discussion => new PostCommenting(
                        discussion.Memorizing(),
                        () => new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc)
                    )
                ).Run(new(Guid.NewGuid(), Guid.NewGuid(), "Welcome"))
                .Match(_ => false, noSuchPost => true, _ => false, _ => false)
        );

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_AnswersNoSuchPost_WhenThePostIsForTheFollowersOfAnAuthorTheMemberDoesNotFollow(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var postId = Guid.NewGuid();
        await new GreetingPost(postId, Guid.NewGuid(), Audience.Followers)
            .Plant(memory);

        Assert.True(
            await memory.ScopedUseCase(
                new EmptyWarps(),
                wish => wish.AuthorId,
                discussion => new PostCommenting(
                    discussion.Memorizing(),
                    () => new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc)
                )
            ).Run(new(Guid.NewGuid(), postId, "Welcome"))
                .Match(_ => false, noSuchPost => true, _ => false, _ => false)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_LeavesNoComment_WhenThereIsNoPost(IFreshMemories memories)
    {
        var memory = memories.Memory();
        await memory.ScopedUseCase(
            new EmptyWarps(),
            wish => wish.AuthorId,
            discussion => new PostCommenting(
                discussion.Memorizing(),
                () => new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc)
            )
        ).Run(new(Guid.NewGuid(), Guid.NewGuid(), "Welcome"));

        Assert.Empty(
            await memory.Entities<Comment>()
                .All()
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_IsUnacceptable_WhenTheTextIsBlank(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var postId = Guid.NewGuid();
        await new GreetingPost(postId)
            .Plant(memory);

        Assert.True(
            await memory.ScopedUseCase(
                new EmptyWarps(),
                wish => wish.AuthorId,
                discussion => new PostCommenting(
                    discussion.Memorizing(),
                    () => new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc)
                )
            ).Run(new(Guid.NewGuid(), postId, " "))
                .Match(_ => false, _ => false, unacceptable => true, _ => false)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_LeavesNoComment_WhenTheTextIsBlank(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var postId = Guid.NewGuid();
        await new GreetingPost(postId)
            .Plant(memory);
        await memory.ScopedUseCase(
            new EmptyWarps(),
            wish => wish.AuthorId,
            discussion => new PostCommenting(
                discussion.Memorizing(),
                () => new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc)
            )
        ).Run(new(Guid.NewGuid(), postId, " "));

        Assert.Empty(
            await memory.Entities<Comment>()
                .All()
                .ToListAsync()
        );
    }
}
