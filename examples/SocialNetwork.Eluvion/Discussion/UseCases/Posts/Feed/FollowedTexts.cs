using Apia;
using Apia.Memory;
using Eluvion.Craft;
using SocialNetwork.Discussion.UseCases.Posts.Feed;

namespace SocialNetwork.Eluvion.Discussion.UseCases.Posts.Feed;

/// <summary>Texts of all authors that the member in the wish follows, newest first.</summary>
public sealed class FollowedTexts(IRecall recall)
    : CraftEnvelope<FeedByMember.Wish, IReadOnlyList<FeedByMember.AuthoredText>>(async (wish, cancel) =>
        await recall.Aggregate(new FeedQuery(wish.MemberId))
            .Select(post => new FeedByMember.AuthoredText(post.PostId, post.AuthorId, post.Text, post.PostedAt))
            .ToListAsync(cancel)
    );
