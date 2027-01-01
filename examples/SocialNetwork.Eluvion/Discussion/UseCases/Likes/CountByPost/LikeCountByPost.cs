using Apia.Memory;
using Eluvion.Refusal;
using Eluvion.Seed;
using Eluvion.UseCase;
using OneOf;

namespace SocialNetwork.Eluvion.Discussion.UseCases.Likes.CountByPost;

/// <summary>Counts the likes of a post.</summary>
public sealed class LikeCountByPost(IRecall discussion)
    : UseCaseEnvelope<LikeCountByPost.Wish, OneOf<int, NoSuch<Guid>>>(seed =>
        seed
            .VerifiedAgainst(new UnknownPost(discussion))
            .Craft(new LikeCount(discussion))
    )
{
    /// <summary>Wish to know how many likes a post has.</summary>
    public sealed record Wish(Guid MemberId, Guid PostId);
}
