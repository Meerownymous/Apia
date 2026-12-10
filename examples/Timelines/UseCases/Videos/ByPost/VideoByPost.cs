using Apia;
using Apia.Memory;
using Apia.Memory.Blobs;
using OneOf;
using Timelines.UseCases.Posts;

namespace Timelines.UseCases.Videos.ByPost;

/// <summary>The video that a post shows, as a blob.</summary>
public sealed class VideoByPost(IRecall recall)
    : UseCaseEnvelope<VideoByPost.Wish, OneOf<AsBlob<Video>, NoSuchVideo>>(async wish =>
    {
        var videoId = await recall.Entity<Post>(wish.PostId)
            .Match(post => post.BlobId, _ => Guid.Empty);
        return await recall.Entity<AsBlob<Video>>(videoId) is { Value: AsBlob<Video> video }
            ? video
            : new NoSuchVideo(wish.PostId);
    })
{
    /// <summary>A person's wish to see the footage of one of their video posts.</summary>
    public sealed record Wish(Guid OwnerId, Guid PostId);
}
