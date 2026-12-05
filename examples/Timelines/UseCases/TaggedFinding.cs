using Apia.Memory;
using Timelines.Query;

namespace Timelines.UseCases;

/// <summary>Finds the posts of the person that carry a label across all their timelines, newest first.</summary>
public sealed class TaggedFinding(IRecall recall) : IUseCase<FindTagged, IReadOnlyList<ListedPost>>
{
    public async Task<IReadOnlyList<ListedPost>> Run(FindTagged request)
        => await recall.Aggregate(
                new ListedPosts(
                    await recall.Aggregate(new PostsTagged(request.OwnerId, request.Label))
                        .ToListAsync()))
            .ToListAsync();
}
