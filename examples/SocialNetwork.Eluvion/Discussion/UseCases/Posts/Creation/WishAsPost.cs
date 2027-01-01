using Eluvion.Craft;
using SocialNetwork.Discussion.UseCases.Posts;

namespace SocialNetwork.Eluvion.Discussion.UseCases.Posts.Creation;

/// <summary>Post with a new id, posted now.</summary>
public sealed class WishAsPost(Func<DateTime> now) : CraftEnvelope<PostCreation.Wish, Post>(wish =>
    new Post(Guid.NewGuid(), wish.AuthorId, wish.Text, now(), wish.Audience)
);
