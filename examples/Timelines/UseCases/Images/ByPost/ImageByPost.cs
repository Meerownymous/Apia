using Apia;
using Apia.Memory;
using Apia.Memory.Blobs;
using OneOf;
using Timelines.UseCases.Posts;

namespace Timelines.UseCases.Images.ByPost;

/// <summary>First image a post shows, as a blob.</summary>
public sealed class ImageByPost(IRecall recall)
    : UseCaseEnvelope<ImageByPost.Wish, OneOf<IBlob<Image>, NoSuchImage>>(async wish =>
    {
        var imageIds = await recall.Entities<Post>()
            .Entity(wish.PostId)
            .Match(
                post =>
                    post.Contents.Where(content => content.Kind == ContentKind.Image)
                        .Select(content => content.BlobId)
                        .ToArray(),
                _ => []
            );
        return imageIds is [var imageId, ..]
            ? await recall.Entities<IBlob<Image>>()
                .Entity(imageId)
                .Match(OneOf<IBlob<Image>, NoSuchImage>.FromT0, _ => new NoSuchImage(wish.PostId))
            : new NoSuchImage(wish.PostId);
    })
{
    /// <summary>Wish to see the image of a post.</summary>
    public sealed record Wish(Guid OwnerId, Guid PostId);
}
