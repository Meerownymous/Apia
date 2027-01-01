using Apia;
using Apia.Memory.Branch;
using Apia.Test.Shared;
using Apia.Test.Shared.Backends;
using Apia.Test.Shared.Planting;
using Eluvion.Refusal;
using Eluvion.UseCase;
using SocialNetwork.Discussion.UseCases.Comments;
using SocialNetwork.Discussion.UseCases.Posts;
using SocialNetwork.Eluvion.Discussion;
using SocialNetwork.Eluvion.Discussion.UseCases.Posts.Commenting;
using SocialNetwork.Tests.Memory;
using SocialNetwork.Tests.Scenarios;
using Xunit;

namespace SocialNetwork.Tests.Eluvion.Discussion.UseCases.Posts;

public sealed class PostCommentingTests
{
    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Yield_PutsTheCommentOfTheMemberUnderThePost(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var postId = Guid.NewGuid();
        await new GreetingPost(postId)
            .Plant(memory);
        var graceId = Guid.NewGuid();
        await memory.ScopedUseCase(
            wish => wish.AuthorId,
            discussion => new PostCommenting(discussion.Memorizing(), () => new DateTime(2026, 1, 1, 12, 1, 0, DateTimeKind.Utc))
        ).Yield(new(graceId, postId, "Welcome!"));

        Assert.Equal(
            [(postId, graceId, "Welcome!", new DateTime(2026, 1, 1, 12, 1, 0, DateTimeKind.Utc))],
            await memory.Entities<Comment>()
                .All()
                .Select(comment => (comment.PostId, comment.AuthorId, comment.Text, comment.CommentedAt))
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Yield_NamesTheMissingPost_BeforeTheBlankText(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var postId = Guid.NewGuid();

        Assert.Equal<object>(
            new NoSuch<Guid>(postId),
            (
                await memory.ScopedUseCase(
                    wish => wish.AuthorId,
                    discussion => new PostCommenting(discussion.Memorizing(), () => new DateTime(2026, 1, 1, 12, 1, 0, DateTimeKind.Utc))
                ).Yield(new(Guid.NewGuid(), postId, " "))
            ).Value
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Yield_LeavesNoComment_WhenThereIsNoPost(IFreshMemories memories)
    {
        var memory = memories.Memory();
        await memory.ScopedUseCase(
            wish => wish.AuthorId,
            discussion => new PostCommenting(discussion.Memorizing(), () => new DateTime(2026, 1, 1, 12, 1, 0, DateTimeKind.Utc))
        ).Yield(new(Guid.NewGuid(), Guid.NewGuid(), "Welcome!"));

        Assert.Empty(
            await memory.Entities<Comment>()
                .All()
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Yield_IsUnacceptable_WhenTheTextIsBlank(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var postId = Guid.NewGuid();
        await new GreetingPost(postId)
            .Plant(memory);

        Assert.Equal<object>(
            new Unacceptable("A comment needs a text."),
            (
                await memory.ScopedUseCase(
                    wish => wish.AuthorId,
                    discussion => new PostCommenting(discussion.Memorizing(), () => new DateTime(2026, 1, 1, 12, 1, 0, DateTimeKind.Utc))
                ).Yield(new(Guid.NewGuid(), postId, " "))
            ).Value
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Yield_AnswersConflict_WhenThePostIsDeletedMeanwhile(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var postId = Guid.NewGuid();
        await new GreetingPost(postId)
            .Plant(memory);

        Assert.Equal<object>(
            new Conflict("The post changed in the meantime. Try again."),
            (
                await new PostCommenting(
                    new CommitDelayingMemorizing(
                        memory.Memorizing(),
                        () => AssertMemory.Commits(() => memory.Commit(branch => branch.Delete<Post>(postId)))
                    ),
                    () => new DateTime(2026, 1, 1, 12, 1, 0, DateTimeKind.Utc)
                ).Yield(new(Guid.NewGuid(), postId, "Welcome!"))
            ).Value
        );
    }
}
