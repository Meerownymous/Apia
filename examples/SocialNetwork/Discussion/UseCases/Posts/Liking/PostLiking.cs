using Apia;
using Apia.Identity;
using Apia.Memory.Branch;
using OneOf;
using SocialNetwork.Discussion.UseCases.Likes;
using SocialNetwork.UseCases;

namespace SocialNetwork.Discussion.UseCases.Posts.Liking;

/// <summary>Adds a member's like to a post, unless they already like it.</summary>
public sealed class PostLiking(IMemorizing discussion)
    : UseCaseEnvelope<PostLiking.Wish, OneOf<PostLiking.Liked, NoSuchPost, AlreadyLiked>>(async (wish, answer) =>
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
                return await branch.Commit()
                    .Match(_ => false, stale => true)
                        ? new AlreadyLiked(wish.PostId)
                        : new Liked(wish.PostId);
            });
    })
{
    /// <summary>Wish to like a post.</summary>
    public sealed record Wish(Guid MemberId, Guid PostId);

    /// <summary>Outcome: the member likes the post.</summary>
    public readonly record struct Liked(Guid PostId);

    private static Like NewLike(Wish wish) =>
        new(
            new LikePairIdentity()
                .Of(wish),
            wish.MemberId,
            wish.PostId
        );

    /// <summary>Identity that gives the same member and post the same id.</summary>
    private sealed class LikePairIdentity() : IdentityEnvelope<Wish>(
        new AsIdentity<Wish>(wish =>
            new BytesIdentity()
                .Of([..wish.MemberId.ToByteArray(), ..wish.PostId.ToByteArray()])
        )
    );
}
