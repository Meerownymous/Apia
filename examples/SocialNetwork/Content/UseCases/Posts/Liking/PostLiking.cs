using Apia;
using Apia.Identity;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using OneOf;
using SocialNetwork.Content.UseCases.Likes;
using SocialNetwork.UseCases;

namespace SocialNetwork.Content.UseCases.Posts.Liking;

/// <summary>Lets a member like a post; one member likes a post once.</summary>
public sealed class PostLiking(IBranches content)
    : UseCaseEnvelope<PostLiking.Wish, OneOf<Like, NoSuchPost, AlreadyLiked>>(async (wish, answer) =>
    {
        var branch = content.Branch();
        var like = NewLike(wish);
        var known = await branch.Recall()
            .Entity<Post>(wish.PostId)
            .Match(_ => true, _ => false);
        var first = await branch.Recall()
            .Entity<Like>(like.LikeId)
            .Match(_ => false, _ => true);
        return await answer.Require(known, () => new NoSuchPost(wish.PostId))
            .Require(first, () => new AlreadyLiked(wish.PostId))
            .Then(async () =>
            {
                await branch.Save(like);
                // A post stays as it was posted, so a stale commit met the same like from elsewhere.
                return await branch.Commit() is { Value: Stale } ? new AlreadyLiked(wish.PostId) : like;
            });
    })
{
    /// <summary>A member's wish to like a post.</summary>
    public sealed record Wish(Guid MemberId, Guid PostId);

    /// <summary>The like the wish asks for.</summary>
    private static Like NewLike(Wish wish) =>
        new(
            new LikeIdentityFromMemberAndPost()
                .Of(wish),
            wish.MemberId,
            wish.PostId
        );

    /// <summary>The id of a like derived from member and post: the same member and the same post have one id.</summary>
    private sealed class LikeIdentityFromMemberAndPost() : IdentityEnvelope<Wish>(wish =>
        new BytesIdentity()
            .Of([..wish.MemberId.ToByteArray(), ..wish.PostId.ToByteArray()])
    );
}
