using Apia;
using Apia.Memory.Blobs;
using Apia.Memory;
using OneOf;
using Timelines.UseCases.Posts;

namespace Timelines.UseCases.Photos.ByPost;

/// <summary>Hands out the photo of a post of the person, which streams its picture.</summary>
public sealed class PhotoByPost(IRecall recall)
    : UseCaseEnvelope<PhotoByPost.Wish, OneOf<AsBlob<Photo>, NoSuchPhoto>>(async wish =>
    {
        var known = await recall.Entity<Post>(wish.PostId)
            .Match(_ => true, _ => false);
        return !known
            ? new NoSuchPhoto(wish.PostId)
            : await recall.Entity<AsBlob<Photo>>(wish.PostId) is { Value: AsBlob<Photo> photo }
                ? photo
                : new NoSuchPhoto(wish.PostId);
    })
{
    /// <summary>A person's wish to see the picture of one of their photo posts.</summary>
    public sealed record Wish(Guid OwnerId, Guid PostId);
}
