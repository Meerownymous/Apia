using Apia;
using Apia.Memory.Branch;
using Eluvion.Craft;
using Timelines.UseCases.Posts;

namespace Timelines.Eluvion.UseCases.Posts.Deletion;

/// <summary>The one post that the wish names, or none.</summary>
public sealed class PostInWish(IBranch branch) : CraftEnvelope<PostDeletion.Wish, Post[]>(wish =>
    branch.Entities<Post>()
        .Entity(wish.PostId)
        .Match(post => new[] { post }, _ => [])
);
