using Apia.Memory;
using Apia.Query;
using Eluvion.Craft;
using Eluvion.Refusal;
using OneOf;
using SocialNetwork.Discussion.UseCases.Likes;

namespace SocialNetwork.Eluvion.Discussion.UseCases.Likes.CountByPost;

/// <summary>Number of likes of the post in the wish.</summary>
public sealed class LikeCount(IRecall recall) : CraftEnvelope<LikeCountByPost.Wish, OneOf<int, NoSuch<Guid>>>(async wish =>
    await recall.Projection(new CountQuery<Like>(like => like.PostId == wish.PostId))
);
