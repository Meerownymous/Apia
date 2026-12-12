using Apia;
using Apia.Memory;
using SocialNetwork.UseCases;

namespace SocialNetwork.Discussion.UseCases.Posts.Feed;

/// <summary>Lists the posts of everyone a member follows, newest first.</summary>
public sealed class FeedByMember(IRecall discussion)
    : UseCaseEnvelope<FeedByMember.Wish, IReadOnlyList<Post>>(async wish =>
        await discussion.Aggregate(
            new FeedByMemberQuery(wish.MemberId)
        ).ToListAsync()
    )
{
    /// <summary>A member's wish to read what the members they follow have posted.</summary>
    public sealed record Wish(Guid MemberId);
}
