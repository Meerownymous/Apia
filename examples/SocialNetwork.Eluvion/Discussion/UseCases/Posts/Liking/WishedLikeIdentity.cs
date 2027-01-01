using Apia.Identity;

namespace SocialNetwork.Eluvion.Discussion.UseCases.Posts.Liking;

/// <summary>Identity of a like, unique for each member and post.</summary>
public sealed class WishedLikeIdentity() : IdentityEnvelope<PostLiking.Wish>(
    new AsIdentity<PostLiking.Wish>(wish =>
        new BytesIdentity()
            .Of([..wish.MemberId.ToByteArray(), ..wish.PostId.ToByteArray()])
    )
);
