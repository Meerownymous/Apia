using Apia;
using Apia.Memory;
using SocialNetwork.UseCases;

namespace SocialNetwork.Discussion.UseCases.Posts.Feed;

/// <summary>Posts of all authors a member follows, newest first.</summary>
public sealed class FeedByMember(IRecall discussion)
    : UseCaseEnvelope<FeedByMember.Wish, IReadOnlyList<FeedByMember.AuthoredText>>(async wish =>
        await discussion.Aggregate(new FeedQuery(wish.MemberId))
            .Select(post => new AuthoredText(post.PostId, post.AuthorId, post.Text, post.PostedAt))
            .ToListAsync()
    )
{
    /// <summary>Wish to read a member's feed.</summary>
    public sealed record Wish(Guid MemberId);

    /// <summary>Text of a post, with its id, its author and its time.</summary>
    public sealed record AuthoredText(Guid PostId, Guid AuthorId, string Text, DateTime PostedAt);
}
