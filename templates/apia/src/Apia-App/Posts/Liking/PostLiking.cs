using Apia;
using Apia.Identity;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using Apia_App.Likes;
using OneOf;

namespace Apia_App.Posts.Liking;

/// <summary>Likes a post, only once for each reader.</summary>
public sealed class PostLiking(IMemorizing memorizing)
    : IUseCase<PostLiking.Wish, OneOf<PostLiking.Liked, NoSuchPost, Stale>>
{
    /// <summary>Wish to like a post.</summary>
    public sealed record Wish(Guid ReaderId, Guid PostId);

    /// <summary>Outcome: the reader likes the post.</summary>
    public sealed record Liked(Guid PostId);

    public async Task<OneOf<Liked, NoSuchPost, Stale>> Run(Wish wish)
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

    private static async Task<OneOf<Liked, NoSuchPost, Stale>> SaveLike(IBranch branch, Wish wish)
    {
        await branch.Save(
            new Like(
                StableLikeId(wish),
                wish.PostId,
                wish.ReaderId
            )
        );
        return await branch.Commit() is { Value: Stale stale }
            ? stale
            : new Liked(wish.PostId);
    }

    private static Guid StableLikeId(Wish wish) =>
        new BytesIdentity()
            .Of([..wish.PostId.ToByteArray(), ..wish.ReaderId.ToByteArray()]);
}
