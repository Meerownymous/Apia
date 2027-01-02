using Apia;
using Apia.Memory.Branch;
using Eluvion.Craft;
using OneOf;
using Replycate;
using Timelines.UseCases.Posts;
using Tonga;

namespace Timelines.Eluvion.UseCases.Posts.Deletion;

/// <summary>NoSuch if the branch has no post with the id in the wish.</summary>
public sealed class UnknownPost(IBranch branch)
    : CraftEnvelope<PostDeletion.Wish, IOptional<OneOf<Done, NoSuch<Guid>, Conflict>>>(
        new ConditionalCraft<PostDeletion.Wish, OneOf<Done, NoSuch<Guid>, Conflict>>(
            wish =>
                branch.Entities<Post>()
                    .Entity(wish.PostId)
                    .Match(_ => false, missing => true),
            wish => new NoSuch<Guid>(wish.PostId)
        )
    );
