using Eluvion.Craft;
using Timelines.UseCases.Posts;

namespace Timelines.Eluvion.UseCases.Timelines.Posting;

/// <summary>Post with a new id, posted now.</summary>
public sealed class WishAsPost(Func<DateTime> now) : CraftEnvelope<TimelinePosting.Wish, Post>(wish =>
    new Post(Guid.NewGuid(), wish.TimelineId, wish.OwnerId, wish.Kind, wish.Text, now())
);
