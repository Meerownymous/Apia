using Apia;
using Apia.Ram;
using Apia_App.Likes;
using Apia_App.Likes.CountByPost;
using Xunit;

namespace Apia_App.Tests.Likes.CountByPost;

public sealed class LikeCountByPostTests
{
    [Fact]
    public async Task Run_CountsTheLikesOfThePostAlone()
    {
        var postId = Guid.NewGuid();
        var memory = new RamMemory(new ApplicationBlueprint());
        var branch = memory.NewBranch();
        await branch.Save(
            new Like(Guid.NewGuid(), postId, Guid.NewGuid())
        );
        await branch.Save(
            new Like(Guid.NewGuid(), postId, Guid.NewGuid())
        );
        await branch.Save(
            new Like(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid())
        );
        await branch.CommitOrThrow();
        Assert.Equal(
            2,
            await new LikeCountByPost(memory.Recall())
                .Run(new(postId))
        );
    }
}
