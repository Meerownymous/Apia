using Apia.Query;
using Eluvion.Craft;
using Timelines.UseCases.Posts.SharedQueries;
using Timelines.UseCases.Posts.TaggedByOwner;

namespace Timelines.Eluvion.UseCases.Posts.TaggedByOwner;

/// <summary>Query for the posts of the person that have the label in the wish.</summary>
public sealed class WishAsPostsQuery() : CraftEnvelope<TaggedPostsByOwner.Wish, IAggregateQuery<PostAndLabels>>(wish =>
    new PostsAndLabelsQuery(new TaggedPostsQuery(wish.OwnerId, wish.Label))
);
