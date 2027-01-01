using Apia;
using Apia.Memory.Branch;
using Eluvion.Craft;
using Eluvion.Refusal;
using OneOf;
using OneOf.Types;
using SocialNetwork.Discussion.UseCases.Likes;
using Tonga;

namespace SocialNetwork.Eluvion.Discussion.UseCases.Posts.Liking;

/// <summary>Conflict if the member already likes the post.</summary>
public sealed class LikedBefore(IBranch branch)
    : CraftEnvelope<PostLiking.Wish, IOptional<OneOf<Success, NoSuch<Guid>, Conflict>>>(
        new ConditionalCraft<PostLiking.Wish, OneOf<Success, NoSuch<Guid>, Conflict>>(
            wish =>
                branch.Entities<Like>()
                    .Entity(
                        new WishedLikeIdentity()
                            .Of(wish)
                    ).Match(like => true, _ => false),
            _ => new Conflict("You already like this post.")
        )
    );
