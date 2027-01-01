using Apia;
using Apia.Memory.Branch;
using Apia.Query;
using Apia.Test.Shared.Backends;
using Apia.Test.Shared.Planting;
using Eluvion.Refusal;
using Eluvion.UseCase;
using SocialNetwork.Discussion.UseCases.Likes;
using SocialNetwork.Discussion.UseCases.Posts;
using SocialNetwork.Eluvion.Discussion;
using SocialNetwork.Eluvion.Discussion.UseCases.Posts.Liking;
using SocialNetwork.Tests.Memory;
using SocialNetwork.Tests.Scenarios;
using Xunit;

namespace SocialNetwork.Tests.Eluvion.Discussion.UseCases.Posts;

public sealed class PostLikingTests
{
    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Yield_AddsTheLikeOfTheMemberToThePost(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var postId = Guid.NewGuid();
        await new GreetingPost(postId)
            .Plant(memory);
        var graceId = Guid.NewGuid();
        await memory.ScopedUseCase(
            wish => wish.MemberId,
            discussion => new PostLiking(discussion.Memorizing())
        ).Yield(new(graceId, postId));

        Assert.Equal(
            [(graceId, postId)],
            await memory.Entities<Like>()
                .All()
                .Select(like => (like.MemberId, like.PostId))
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Yield_AnswersConflict_WhenTheMemberLikesThePostAgain(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var postId = Guid.NewGuid();
        await new GreetingPost(postId)
            .Plant(memory);
        var wish = new PostLiking.Wish(Guid.NewGuid(), postId);
        var liking = new PostLiking(memory.Memorizing());
        await liking.Yield(wish);

        Assert.Equal<object>(
            new Conflict("You already like this post."),
            (
                await liking.Yield(wish)
            ).Value
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Yield_KeepsOneLike_WhenTheMemberLikesThePostAgain(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var postId = Guid.NewGuid();
        await new GreetingPost(postId)
            .Plant(memory);
        var wish = new PostLiking.Wish(Guid.NewGuid(), postId);
        var liking = new PostLiking(memory.Memorizing());
        await liking.Yield(wish);
        await liking.Yield(wish);

        Assert.Equal(
            1,
            await memory.Recall()
                .Projection(new CountQuery<Like>())
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Yield_AddsALike_WhenTheMemberLikesAnotherPost(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var postId = Guid.NewGuid();
        var otherPostId = Guid.NewGuid();
        await new Scenario(
            new GreetingPost(postId),
            new GreetingPost(otherPostId)
        ).Plant(memory);
        var graceId = Guid.NewGuid();
        var liking = new PostLiking(memory.Memorizing());
        await liking.Yield(new(graceId, postId));
        await liking.Yield(new(graceId, otherPostId));

        Assert.Equal(
            2,
            await memory.Recall()
                .Projection(new CountQuery<Like>())
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Yield_AnswersNoSuch_WhenThePostIsForFollowersOnly(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var postId = Guid.NewGuid();
        await new GreetingPost(postId, Guid.NewGuid(), Audience.Followers)
            .Plant(memory);

        Assert.Equal<object>(
            new NoSuch<Guid>(postId),
            (
                await memory.ScopedUseCase(
                    wish => wish.MemberId,
                    discussion => new PostLiking(discussion.Memorizing())
                ).Yield(new(Guid.NewGuid(), postId))
            ).Value
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Yield_LeavesNoLike_WhenThereIsNoPost(IFreshMemories memories)
    {
        var memory = memories.Memory();
        await new PostLiking(memory.Memorizing())
            .Yield(new(Guid.NewGuid(), Guid.NewGuid()));

        Assert.Empty(
            await memory.Entities<Like>()
                .All()
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Yield_AnswersConflict_WhenTheSameLikeComesFirst(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var postId = Guid.NewGuid();
        await new GreetingPost(postId)
            .Plant(memory);
        var wish = new PostLiking.Wish(Guid.NewGuid(), postId);

        Assert.Equal<object>(
            new Conflict("The post or your like changed in the meantime. Try again."),
            (
                await new PostLiking(
                    new CommitDelayingMemorizing(
                        memory.Memorizing(),
                        () =>
                            new PostLiking(memory.Memorizing())
                                .Yield(wish)
                    )
                ).Yield(wish)
            ).Value
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Yield_KeepsBothLikes_WhenTwoMembersOverlap(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var postId = Guid.NewGuid();
        await new GreetingPost(postId)
            .Plant(memory);
        await new PostLiking(
            new CommitDelayingMemorizing(
                memory.Memorizing(),
                () =>
                    new PostLiking(memory.Memorizing())
                        .Yield(new(Guid.NewGuid(), postId))
            )
        ).Yield(new(Guid.NewGuid(), postId));

        Assert.Equal(
            2,
            await memory.Recall()
                .Projection(new CountQuery<Like>())
        );
    }
}
