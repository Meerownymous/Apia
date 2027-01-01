using Apia;
using Apia.Memory;
using Apia.Memory.Blobs;
using Apia.Memory.Store;
using Eluvion.Craft;
using Eluvion.Refusal;
using OneOf;
using Timelines.UseCases.Images;
using Timelines.UseCases.Posts;

namespace Timelines.Eluvion.UseCases.Images.ByPost;

/// <summary>First image of the post in the wish, or NoSuch if the post shows none.</summary>
public sealed class FirstImageOfPost(IRecall recall)
    : CraftEnvelope<ImageByPost.Wish, OneOf<IBlob<ImageByPost.ImageFormat>, NoSuch<Guid>>>(async wish =>
    {
        var imageIds = await ImageIds(recall, wish.PostId);
        return imageIds is [var imageId, ..]
            ? await recall.Blobs<Image>()
                .Entity(imageId)
                .Match<IBlob<Image>, NotFound, OneOf<IBlob<ImageByPost.ImageFormat>, NoSuch<Guid>>>(
                    image => image.Mapped(details => new ImageByPost.ImageFormat(details.MediaType)),
                    _ => new NoSuch<Guid>(wish.PostId)
                )
            : new NoSuch<Guid>(wish.PostId);
    })
{
    private static Task<Guid[]> ImageIds(IRecall recall, Guid postId) =>
        recall.Entities<Post>()
            .Entity(postId)
            .Match(
                post =>
                    post.Contents.Where(content => content.Kind == ContentKind.Image)
                        .Select(content => content.BlobId)
                        .ToArray(),
                _ => []
            );
}
