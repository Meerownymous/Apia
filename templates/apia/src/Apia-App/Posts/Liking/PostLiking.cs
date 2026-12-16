using Apia;
using Apia.Identity;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using Apia_App.Likes;
using OneOf;

namespace Apia_App.Posts.Liking;

/// <summary>Likes a post, once for each reader.</summary>
public sealed class PostLiking(IMemorizing memorizing)
    : IUseCase<PostLiking.Wish, OneOf<Like, NoSuchPost, Stale>>
{
    /// <summary>A reader's wish to like a post.</summary>
    public sealed record Wish(Guid ReaderId, Guid PostId);

    public async Task<OneOf<Like, NoSuchPost, Stale>> Run(Wish wish)
    {
        // The branch remembers what it reads, so the commit fails where the post has changed since.
        var branch = memorizing.NewBranch();
        var known = await branch.Recall()
            .Entities<Post>()
            .Entity(wish.PostId)
            .Match(post => true, _ => false);
        return known
            ? await SavedLike(branch, wish)
            : new NoSuchPost(wish.PostId);
    }

    /// <summary>The like the wish asks for, saved.</summary>
    private static async Task<OneOf<Like, NoSuchPost, Stale>> SavedLike(IBranch branch, Wish wish)
    {
        // A like is an entity of its own, so many readers like one post at once.
        var like = new Like(
            LikeId(wish),
            wish.PostId,
            wish.ReaderId
        );
        await branch.Save(like);
        return await branch.Commit() is { Value: Stale stale }
            ? stale
            : like;
    }

    /// <summary>The id of the like, the same for each wish of one reader for one post.</summary>
    private static Guid LikeId(Wish wish) =>
        new BytesIdentity()
            .Of(
                [..wish.PostId.ToByteArray(), ..wish.ReaderId.ToByteArray()]
            );
}
