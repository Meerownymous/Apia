using Apia;
using Apia.Identity;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using Apia_App.Likes;
using OneOf;
using OneOf.Types;

namespace Apia_App.Posts.Liking;

/// <summary>Likes a post, only once for each reader.</summary>
public sealed class PostLiking(IMemorizing memorizing)
    : IUseCase<PostLiking.Wish, OneOf<Success, NoSuchPost, Conflict>>
{
    /// <summary>Wish to like a post.</summary>
    public sealed record Wish(Guid ReaderId, Guid PostId);

    public async Task<OneOf<Success, NoSuchPost, Conflict>> Run(Wish wish)
    {
        var branch = memorizing.NewBranch();
        var known = await branch.Recall()
            .Entities<Post>()
            .Entity(wish.PostId)
            .Match(post => true, _ => false);
        return known
            ? await SaveLike(branch, wish)
            : new NoSuchPost(wish.PostId);
    }

    private static async Task<OneOf<Success, NoSuchPost, Conflict>> SaveLike(IBranch branch, Wish wish)
    {
        await branch.Save(
            new Like(
                StableLikeId(wish),
                wish.PostId,
                wish.ReaderId
            )
        );
        return await branch.Commit() is { Value: Stale }
            ? new Conflict("The post or your like changed in the meantime. Try again.")
            : new Success();
    }

    private static Guid StableLikeId(Wish wish) =>
        new BytesIdentity()
            .Of([..wish.PostId.ToByteArray(), ..wish.ReaderId.ToByteArray()]);
}
