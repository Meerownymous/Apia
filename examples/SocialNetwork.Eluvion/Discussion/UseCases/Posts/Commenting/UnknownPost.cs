using Apia;
using Apia.Memory.Branch;
using Eluvion.Craft;
using OneOf;
using Replycate;
using SocialNetwork.Discussion.UseCases.Posts;
using Tonga;

namespace SocialNetwork.Eluvion.Discussion.UseCases.Posts.Commenting;

/// <summary>NoSuch if the branch has no post with the id in the wish.</summary>
public sealed class UnknownPost(IBranch branch)
    : CraftEnvelope<PostCommenting.Wish, IOptional<OneOf<Done, NoSuch<Guid>, Unacceptable, Conflict>>>(
        new ConditionalCraft<PostCommenting.Wish, OneOf<Done, NoSuch<Guid>, Unacceptable, Conflict>>(
            wish =>
                branch.Entities<Post>()
                    .Entity(wish.PostId)
                    .Match(_ => false, missing => true),
            wish => new NoSuch<Guid>(wish.PostId)
        )
    );
