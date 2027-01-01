using Apia.Memory;
using Eluvion.Seed;
using Eluvion.UseCase;

namespace SocialNetwork.Eluvion.Discussion.UseCases.Posts.Feed;

/// <summary>Posts of all authors a member follows, newest first.</summary>
public sealed class FeedByMember(IRecall discussion)
    : UseCaseEnvelope<FeedByMember.Wish, IReadOnlyList<FeedByMember.AuthoredText>>(seed =>
        seed
            .Craft(new FollowedTexts(discussion))
    )
{
    /// <summary>Wish to read a member's feed.</summary>
    public sealed record Wish(Guid MemberId);

    /// <summary>Text of a post, with its id, its author and its time.</summary>
    public sealed record AuthoredText(Guid PostId, Guid AuthorId, string Text, DateTime PostedAt);
}
