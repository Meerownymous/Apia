using Apia;
using Apia.Identity;
using Apia.Memory.Branch;
using OneOf;
using SocialNetwork.Discussion.UseCases.Likes;
using SocialNetwork.UseCases;

namespace SocialNetwork.Discussion.UseCases.Posts.Liking;

/// <summary>Adds the like of a member to a post, unless they like it already.</summary>
public sealed class PostLiking(IMemorizing discussion)
    : UseCaseEnvelope<PostLiking.Wish, OneOf<Like, NoSuchPost, AlreadyLiked>>(async (wish, answer) =>
    {
        var branch = discussion.NewBranch();
        var like = NewLike(wish);
        var known = await branch.Recall()
            .Entities<Post>()
            .Entity(wish.PostId)
            .Match(post => true, _ => false);
        var unliked = await branch.Recall()
            .Entities<Like>()
            .Entity(like.LikeId)
            .Match(_ => false, notFound => true);
        return await answer.Require(known, () => new NoSuchPost(wish.PostId))
            .Require(unliked, () => new AlreadyLiked(wish.PostId))
            .Then(async () =>
            {
                await branch.Save(like);
                // A post never changes, so a stale commit means that someone else has saved the same like.
                return await branch.Commit()
                    .Match(_ => false, stale => true)
                        ? new AlreadyLiked(wish.PostId)
                        : like;
            });
    })
{
    /// <summary>A member's wish to like a post.</summary>
    public sealed record Wish(Guid MemberId, Guid PostId);

    /// <summary>The like that the wish asks for.</summary>
    private static Like NewLike(Wish wish) =>
        new(
            new LikePairIdentity()
                .Of(wish),
            wish.MemberId,
            wish.PostId
        );

    /// <summary>The identity of a like, which is the same for the same member and post.</summary>
    private sealed class LikePairIdentity() : IdentityEnvelope<Wish>(
        new AsIdentity<Wish>(wish =>
            new BytesIdentity()
                .Of([..wish.MemberId.ToByteArray(), ..wish.PostId.ToByteArray()])
        )
    );
}
