using Apia;
using Apia.Memory;
using Apia.Memory.Blobs;
using Apia.Memory.Store;
using OneOf;
using Timelines.UseCases.Posts;

namespace Timelines.UseCases.Images.ByPost;

/// <summary>First image in a post, as a blob.</summary>
public sealed class ImageByPost(IRecall recall)
    : UseCaseEnvelope<ImageByPost.Wish, OneOf<IBlob<ImageByPost.ImageFormat>, NoSuchImage>>(async wish =>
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
                .Match<IBlob<Image>, NotFound, OneOf<IBlob<ImageFormat>, NoSuchImage>>(
                    image =>
                        new MappedBlob<Image, ImageFormat>(
                            image,
                            details => new ImageFormat(details.MediaType)
                        ),
                    _ => new NoSuchImage(wish.PostId)
                )
            : new NoSuchImage(wish.PostId);
    })
{
    /// <summary>Wish to see the image of a post.</summary>
    public sealed record Wish(Guid OwnerId, Guid PostId);

    /// <summary>Media type of an image's raw data.</summary>
    public sealed record ImageFormat(string MediaType);
}
