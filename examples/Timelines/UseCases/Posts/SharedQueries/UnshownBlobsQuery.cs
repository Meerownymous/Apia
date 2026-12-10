using Apia;
using Apia.Memory;
using Apia.Query;

namespace Timelines.UseCases.Posts.SharedQueries;

/// <summary>The blob of each given post that no post of the recall shows, each blob once.</summary>
public sealed class UnshownBlobsQuery(IReadOnlyCollection<Post> posts) : AggregateQueryEnvelope<UnshownBlob>(
    recall => UnshownBlobs(recall, posts)
)
{
    /// <summary>The blob of each post that no post of the recall shows, each blob once.</summary>
    private static async IAsyncEnumerable<UnshownBlob> UnshownBlobs(IRecall recall, IReadOnlyCollection<Post> posts)
    {
        var blobIds = posts.Select(post => post.BlobId)
            .Where(blobId => blobId != Guid.Empty)
            .ToHashSet();
        var shownIds = await recall.Matching<Post>(post => blobIds.Contains(post.BlobId))
            .Select(post => post.BlobId)
            .ToHashSetAsync();
        foreach (var post in
            posts.Where(post => blobIds.Contains(post.BlobId) && !shownIds.Contains(post.BlobId))
                .DistinctBy(post => post.BlobId)
        )
            yield return new UnshownBlob(post.Kind, post.BlobId);
    }
}
