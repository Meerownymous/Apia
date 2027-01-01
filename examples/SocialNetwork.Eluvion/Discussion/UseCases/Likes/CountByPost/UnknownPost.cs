using Apia;
using Apia.Memory;
using Eluvion.Craft;
using Eluvion.Refusal;
using OneOf;
using SocialNetwork.Discussion.UseCases.Posts;
using Tonga;

namespace SocialNetwork.Eluvion.Discussion.UseCases.Likes.CountByPost;

/// <summary>NoSuch if the recall has no post with the id in the wish.</summary>
public sealed class UnknownPost(IRecall recall)
    : CraftEnvelope<LikeCountByPost.Wish, IOptional<OneOf<int, NoSuch<Guid>>>>(
        new ConditionalCraft<LikeCountByPost.Wish, OneOf<int, NoSuch<Guid>>>(
            wish =>
                recall.Entities<Post>()
                    .Entity(wish.PostId)
                    .Match(_ => false, missing => true),
            wish => new NoSuch<Guid>(wish.PostId)
        )
    );
