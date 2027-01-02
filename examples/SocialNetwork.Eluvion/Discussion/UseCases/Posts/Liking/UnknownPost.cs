using Apia;
using Apia.Memory.Branch;
using Eluvion.Craft;
using OneOf;
using Replycate;
using SocialNetwork.Discussion.UseCases.Posts;
using Tonga;

namespace SocialNetwork.Eluvion.Discussion.UseCases.Posts.Liking;

/// <summary>NoSuch if the branch has no post with the id in the wish.</summary>
public sealed class UnknownPost(IBranch branch)
    : CraftEnvelope<PostLiking.Wish, IOptional<OneOf<Done, NoSuch<Guid>, Conflict>>>(
        new ConditionalCraft<PostLiking.Wish, OneOf<Done, NoSuch<Guid>, Conflict>>(
            wish =>
                branch.Entities<Post>()
                    .Entity(wish.PostId)
                    .Match(_ => false, missing => true),
            wish => new NoSuch<Guid>(wish.PostId)
        )
    );
