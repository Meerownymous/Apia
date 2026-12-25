using Apia;
using Apia.Memory;
using SocialNetwork.UseCases;

namespace SocialNetwork.Discussion.UseCases.Posts.Feed;

/// <summary>Lists the posts of all authors that a member follows, the newest first.</summary>
public sealed class FeedByMember(IRecall discussion)
    : UseCaseEnvelope<FeedByMember.Wish, IReadOnlyList<Post>>(async wish =>
        await discussion.Aggregate(
            new FeedQuery(wish.MemberId)
        ).ToListAsync()
    )
{
    /// <summary>A member's wish to read the posts of the members they follow.</summary>
    public sealed record Wish(Guid MemberId);
}
