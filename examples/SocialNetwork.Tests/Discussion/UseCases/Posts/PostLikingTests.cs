using Apia;
using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Test.Shared;
using Apia.Test.Shared.Backends;
using Apia.Test.Shared.Planting;
using Replycate;
using SocialNetwork.Discussion;
using SocialNetwork.Discussion.UseCases.Likes;
using SocialNetwork.Discussion.UseCases.Posts;
using SocialNetwork.Discussion.UseCases.Posts.Liking;
using SocialNetwork.SocialGraph.UseCases.Follows;
using SocialNetwork.Tests.Memory;
using SocialNetwork.Tests.Racing;
using SocialNetwork.Tests.Scenarios;
using SocialNetwork.UseCases;
using Xunit;

namespace SocialNetwork.Tests.Discussion.UseCases.Posts;

public sealed class PostLikingTests
{
    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_AddsTheLikeOfTheMemberToThePost(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var postId = Guid.NewGuid();
        var graceId = Guid.NewGuid();
        await new GreetingPost(postId)
            .Plant(memory);
        await memory.ScopedUseCase(
            wish => wish.MemberId,
            discussion => new PostLiking(discussion.Memorizing())
        ).Run(new(graceId, postId));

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
    public async Task Run_AddsTheLike_WhenTheMemberFollowsTheAuthorOfAPostForFollowers(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var adaId = Guid.NewGuid();
        var graceId = Guid.NewGuid();
        var postId = Guid.NewGuid();
        await new Scenario(
            new PlantableEntity<Follow>(new(Guid.NewGuid(), adaId, graceId)),
            new GreetingPost(postId, graceId, Audience.Followers)
        ).Plant(memory);

        Assert.True(
            await memory.ScopedUseCase(
                wish => wish.MemberId,
                discussion => new PostLiking(discussion.Memorizing())
            ).Run(new(adaId, postId))
                .Match(liked => true, _ => false, _ => false, _ => false)
        );
    }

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
                wish => wish.MemberId,
                discussion => new PostLiking(discussion.Memorizing())
            ).Run(new(Guid.NewGuid(), postId))
                .Match(_ => false, noSuchPost => true, _ => false, _ => false)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_AnswersAlreadyLiked_FromReadsByIdAlone(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var postId = Guid.NewGuid();
        await new GreetingPost(postId)
            .Plant(memory);
        var liking = new AsMemory(
            memory.Recall(),
            new QuestionForbiddingMemorizing(memory.Memorizing())
        ).ScopedUseCase(
            wish => wish.MemberId,
            discussion => new PostLiking(discussion.Memorizing())
        );
        var wish = new PostLiking.Wish(Guid.NewGuid(), postId);
        await liking.Run(wish);

        Assert.True(
            await liking.Run(wish)
                .Match(_ => false, _ => false, alreadyLiked => true, _ => false)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_KeepsOneLike_WhenTheMemberLikesThePostAgain(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var postId = Guid.NewGuid();
        await new GreetingPost(postId)
            .Plant(memory);
        var liking = memory.ScopedUseCase(
            wish => wish.MemberId,
            discussion => new PostLiking(discussion.Memorizing())
        );
        var wish = new PostLiking.Wish(Guid.NewGuid(), postId);
        await liking.Run(wish);
        await liking.Run(wish);

        Assert.Equal(
            1,
            await memory.Entities<Like>()
                .All()
                .CountAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_AnswersTheLike_WhenTheMemberLikesAnotherPost(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var postId = Guid.NewGuid();
        var otherPostId = Guid.NewGuid();
        await new Scenario(
            new GreetingPost(postId),
            new GreetingPost(otherPostId)
        ).Plant(memory);
        var graceId = Guid.NewGuid();
        var liking = memory.ScopedUseCase(
            wish => wish.MemberId,
            discussion => new PostLiking(discussion.Memorizing())
        );
        await liking.Run(new(graceId, postId));

        Assert.True(
            await liking.Run(new(graceId, otherPostId))
                .Match(liked => true, _ => false, _ => false, _ => false)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_AnswersNoSuchPost_WhenThereIsNone(IFreshMemories memories) =>
        Assert.True(
            await memories.Memory()
                .ScopedUseCase(
                    wish => wish.MemberId,
                    discussion => new PostLiking(discussion.Memorizing())
                ).Run(new(Guid.NewGuid(), Guid.NewGuid()))
                .Match(_ => false, noSuchPost => true, _ => false, _ => false)
        );

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_LeavesNoLike_WhenThereIsNoPost(IFreshMemories memories)
    {
        var memory = memories.Memory();
        await memory.ScopedUseCase(
            wish => wish.MemberId,
            discussion => new PostLiking(discussion.Memorizing())
        ).Run(new(Guid.NewGuid(), Guid.NewGuid()));

        Assert.Empty(
            await memory.Entities<Like>()
                .All()
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_AnswersConflict_WhenThePostIsDeletedMeanwhile(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var postId = Guid.NewGuid();
        await new GreetingPost(postId)
            .Plant(memory);

        Assert.Equal<object>(
            new Conflict("The post or your like changed in the meantime. Try again."),
            (
                await memory.ScopedUseCase(
                    wish => wish.MemberId,
                    discussion =>
                        new PostLiking(
                            new CommitDelayingMemorizing(
                                discussion.Memorizing(),
                                () => AssertMemory.Commits(() => memory.Commit(branch => branch.Delete<Post>(postId)))
                            )
                        )
                ).Run(new(Guid.NewGuid(), postId))
            ).Value
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_AnswersOneLike_WhenOneMemberRacesToLikeAPost(IFreshMemories memories)
    {
        const int RACERS = 8;
        var memory = memories.Memory();
        var postId = Guid.NewGuid();
        await new GreetingPost(postId)
            .Plant(memory);

        Assert.Equal(
            [1],
            (
                await memory.Memorizing()
                    .RacingUseCase(memorizing => new ScopedLiking(memory.Recall(), memorizing))
                    .Run(_ =>
                        Enumerable.Repeat(
                            new PostLiking.Wish(Guid.NewGuid(), postId),
                            RACERS
                        ).ToList()
                    )
            ).Select(outcomes => outcomes.Count(outcome => outcome.Match(liked => true, _ => false, _ => false, _ => false)))
                .Distinct()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_AnswersEveryLike_WhenManyLikeAPostAtOnce(IFreshMemories memories)
    {
        const int RACERS = 8;
        var memory = memories.Memory();
        var postId = Guid.NewGuid();
        await new GreetingPost(postId)
            .Plant(memory);

        Assert.Equal(
            [RACERS],
            (
                await memory.Memorizing()
                    .RacingUseCase(memorizing => new ScopedLiking(memory.Recall(), memorizing))
                    .Run(_ =>
                        Enumerable.Range(0, RACERS)
                            .Select(_ => new PostLiking.Wish(Guid.NewGuid(), postId))
                            .ToList()
                    )
            ).Select(outcomes => outcomes.Count(outcome => outcome.Match(liked => true, _ => false, _ => false, _ => false)))
                .Distinct()
        );
    }
}
