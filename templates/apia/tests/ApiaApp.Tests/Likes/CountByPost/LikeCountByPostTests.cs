using Apia;
using Apia.Ram;
using ApiaApp.Likes;
using ApiaApp.Likes.CountByPost;
using Xunit;

namespace ApiaApp.Tests.Likes.CountByPost;

public sealed class LikeCountByPostTests
{
    [Fact]
    public async Task Run_CountsTheLikesOfThePostAlone()
    {
        var postId = Guid.NewGuid();
        var memory = new RamMemory(new ApiaAppBlueprint());
        var branch = memory.NewBranch();
        await branch.Save(new Like(Guid.NewGuid(), postId, Guid.NewGuid()));
        await branch.Save(new Like(Guid.NewGuid(), postId, Guid.NewGuid()));
        await branch.Save(new Like(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid()));
        await branch.Commit();
        Assert.Equal(
            2,
            await new LikeCountByPost(memory.Recall())
                .Run(new(postId))
        );
    }
}
