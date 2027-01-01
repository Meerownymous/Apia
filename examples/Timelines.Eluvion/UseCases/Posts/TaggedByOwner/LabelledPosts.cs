using Apia;
using Apia.Memory;
using Apia.Query;
using Eluvion.Craft;
using Timelines.UseCases.Posts.SharedQueries;

namespace Timelines.Eluvion.UseCases.Posts.TaggedByOwner;

/// <summary>Posts that the query finds, in its order.</summary>
public sealed class LabelledPosts(IRecall recall)
    : CraftEnvelope<IAggregateQuery<PostAndLabels>, IReadOnlyList<TaggedPostsByOwner.LabelledPost>>(async (query, cancel) =>
        await recall.Aggregate(query)
            .Select(Labelled)
            .ToListAsync(cancel)
    )
{
    private static TaggedPostsByOwner.LabelledPost Labelled(PostAndLabels stored) =>
        new(
            stored.Post.PostId,
            stored.Post.TimelineId,
            new ShownKindText(stored.Post)
                .Str(),
            stored.Post.Text,
            stored.Post.PostedAt,
            stored.Labels
        );
}
