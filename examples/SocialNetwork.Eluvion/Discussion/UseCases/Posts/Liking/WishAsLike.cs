using Eluvion.Craft;
using SocialNetwork.Discussion.UseCases.Likes;

namespace SocialNetwork.Eluvion.Discussion.UseCases.Posts.Liking;

/// <summary>Like with an id made from its member and its post.</summary>
public sealed class WishAsLike() : CraftEnvelope<PostLiking.Wish, Like>(wish =>
    new Like(
        new WishedLikeIdentity()
            .Of(wish),
        wish.MemberId,
        wish.PostId
    )
);
