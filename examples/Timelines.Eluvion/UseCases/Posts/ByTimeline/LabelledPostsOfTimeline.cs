using Apia;
using Apia.Memory;
using Eluvion.Craft;
using Eluvion.Refusal;
using OneOf;
using Timelines.UseCases.Posts.SharedQueries;

namespace Timelines.Eluvion.UseCases.Posts.ByTimeline;

/// <summary>Posts of the timeline in the wish with their labels, newest first.</summary>
public sealed class LabelledPostsOfTimeline(IRecall recall)
    : CraftEnvelope<PostsByTimeline.Wish, OneOf<IReadOnlyList<PostsByTimeline.LabelledPost>, NoSuch<Guid>>>(async (wish, cancel) =>
        await recall.Aggregate(new PostsAndLabelsQuery(new PostsByTimelineQuery(wish.TimelineId)))
            .Select(Labelled)
            .ToListAsync(cancel)
    )
{
    private static PostsByTimeline.LabelledPost Labelled(PostAndLabels stored) =>
        new(
            stored.Post.PostId,
            new ShownKindText(stored.Post)
                .Str(),
            stored.Post.Text,
            stored.Post.PostedAt,
            stored.Labels
        );
}
