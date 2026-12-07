using Apia.Memory;
using Timelines.Query;

namespace Timelines.UseCases.FindingTagged;

/// <summary>Finds the posts of the person that carry a label across all their timelines, newest first.</summary>
public sealed class TaggedFinding(IRecall recall) : UseCaseEnvelope<FindTagged, IReadOnlyList<ListedPost>>(
    new AsUseCase<FindTagged, IReadOnlyList<ListedPost>>(async request =>
        await recall.Aggregate(new ListedPosts(new PostsTagged(request.OwnerId, request.Label))).ToListAsync()
    )
);
