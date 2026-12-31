using Apia;
using Apia.Memory;
using Apia.Memory.Blobs;
using Apia.Memory.Store;
using OneOf;
using Timelines.UseCases.Posts;

namespace Timelines.UseCases.Videos.ByPost;

/// <summary>First video in a post, as a blob.</summary>
public sealed class VideoByPost(IRecall recall)
    : UseCaseEnvelope<VideoByPost.Wish, OneOf<IBlob<VideoByPost.VideoFormat>, NoSuchVideo>>(async wish =>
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
                .Match<IBlob<Video>, NotFound, OneOf<IBlob<VideoFormat>, NoSuchVideo>>(
                    video =>
                        new MappedBlob<Video, VideoFormat>(
                            video,
                            details => new VideoFormat(details.MediaType)
                        ),
                    _ => new NoSuchVideo(wish.PostId)
                )
            : new NoSuchVideo(wish.PostId);
    })
{
    /// <summary>Wish to see the video of a post.</summary>
    public sealed record Wish(Guid OwnerId, Guid PostId);

    /// <summary>Media type of a video's raw data.</summary>
    public sealed record VideoFormat(string MediaType);
}
