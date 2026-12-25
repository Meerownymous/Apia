using Apia;
using Apia.Memory;
using SocialNetwork.UseCases;

namespace SocialNetwork.Discussion.UseCases.Posts.Feed;

/// <summary>Posts of all authors a member follows, newest first.</summary>
public sealed class FeedByMember(IRecall discussion)
    : UseCaseEnvelope<FeedByMember.Wish, IReadOnlyList<Post>>(async wish =>
        await discussion.Aggregate(
            new FeedQuery(wish.MemberId)
        ).ToListAsync()
    )
{
    /// <summary>Wish to read a member's feed.</summary>
    public sealed record Wish(Guid MemberId);
}
