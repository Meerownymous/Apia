using Apia;
using Apia.Memory;
using Apia.Query;

namespace Timelines.UseCases.Posts.SharedQueries;

/// <summary>A query for the images and videos of the given posts that no stored post shows.</summary>
// Each blob comes once.
public sealed class UnshownContentsQuery(IReadOnlyCollection<Post> posts) : AggregateQueryEnvelope<PostContent>(
    recall => UnshownContents(recall, posts)
)
{
    /// <summary>The images and videos of these posts that no stored post shows, each blob once.</summary>
    private static async IAsyncEnumerable<PostContent> UnshownContents(IRecall recall, IReadOnlyCollection<Post> posts)
    {
        var contents = posts.SelectMany(post => post.Contents)
            .DistinctBy(content => content.BlobId)
            .ToList();
        var blobIds = contents.Select(content => content.BlobId)
            .ToHashSet();
        var shownIds = await recall.Entities<Post>()
            .Matching(post => post.Contents.Any(content => blobIds.Contains(content.BlobId)))
            .SelectMany(post => post.Contents.ToAsyncEnumerable())
            .Select(content => content.BlobId)
            .ToHashSetAsync();
        foreach (var content in
            contents.Where(content => !shownIds.Contains(content.BlobId))
        )
            yield return content;
    }
}
