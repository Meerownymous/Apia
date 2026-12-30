using Apia;
using Apia.Memory;
using Apia.Query;

namespace Timelines.UseCases.Posts.SharedQueries;

/// <summary>Images and videos of the given posts that no stored post shows.</summary>
// Each blob appears only once.
public sealed class UnshownContentsQuery(IReadOnlyCollection<Post> posts) : AggregateQueryEnvelope<PostContent>(recall => UnshownContents(recall, posts))
{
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
