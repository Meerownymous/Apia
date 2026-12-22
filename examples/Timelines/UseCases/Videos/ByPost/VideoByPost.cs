using Apia;
using Apia.Memory;
using Apia.Memory.Blobs;
using OneOf;
using Timelines.UseCases.Posts;

namespace Timelines.UseCases.Videos.ByPost;

/// <summary>The first video that a post shows, as a blob.</summary>
public sealed class VideoByPost(IRecall recall)
    : UseCaseEnvelope<VideoByPost.Wish, OneOf<IBlob<Video>, NoSuchVideo>>(async wish =>
    {
        var videoIds = await recall.Entities<Post>()
            .Entity(wish.PostId)
            .Match(
                post =>
                    post.Contents.Where(content => content.Kind == ContentKind.Video)
                        .Select(content => content.BlobId)
                        .ToArray(),
                _ => []
            );
        return videoIds is [var videoId, ..]
            ? await recall.Entities<IBlob<Video>>()
                .Entity(videoId)
                .Match(OneOf<IBlob<Video>, NoSuchVideo>.FromT0, _ => new NoSuchVideo(wish.PostId))
            : new NoSuchVideo(wish.PostId);
    })
{
    /// <summary>A person's wish to see the footage of one of their video posts.</summary>
    public sealed record Wish(Guid OwnerId, Guid PostId);
}
