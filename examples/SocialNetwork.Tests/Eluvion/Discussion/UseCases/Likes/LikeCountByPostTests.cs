using Apia;
using Apia.Test.Shared.Backends;
using Apia.Test.Shared.Planting;
using Eluvion.Refusal;
using Eluvion.UseCase;
using SocialNetwork.Eluvion.Discussion.UseCases.Likes.CountByPost;
using SocialNetwork.Tests.Memory;
using SocialNetwork.Tests.Scenarios;
using Xunit;

namespace SocialNetwork.Tests.Eluvion.Discussion.UseCases.Likes;

public sealed class LikeCountByPostTests
{
    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Yield_CountsTheLikesOfThePost(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var postId = Guid.NewGuid();
        await new Scenario(
            new GreetingPost(postId, new BelongingLikes(3)),
            new GreetingPost(Guid.NewGuid(), new BelongingLikes(2))
        ).Plant(memory);

        Assert.Equal(
            3,
            (
                await new LikeCountByPost(memory.Recall())
                    .Yield(new(Guid.NewGuid(), postId))
            ).Match(count => count, _ => 0)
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
                await new LikeCountByPost(
                    memories.Memory()
                        .Recall()
                ).Yield(new(Guid.NewGuid(), postId))
            ).Value
        );
    }
}
