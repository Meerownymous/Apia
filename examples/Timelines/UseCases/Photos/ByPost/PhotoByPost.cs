using Apia;
using Apia.Blobs;
using Apia.Memory;
using OneOf;
using Timelines.UseCases.Posts;

namespace Timelines.UseCases.Photos.ByPost;

/// <summary>Hands out the photo of a post of the person, which streams its picture.</summary>
public sealed class PhotoByPost(IRecall recall)
    : UseCaseEnvelope<PhotoByPost.Wish, OneOf<Blob<Photo>, NoSuchPhoto>>(async wish =>
    {
        var owns = await Owns(recall, wish);
        return !owns
            ? new NoSuchPhoto(wish.PostId)
            : await recall.Entity<Blob<Photo>>(wish.PostId) is { Value: Blob<Photo> photo }
                ? photo
                : new NoSuchPhoto(wish.PostId);
    })
{
    /// <summary>A person's wish to see the picture of one of their photo posts.</summary>
    public sealed record Wish(Guid OwnerId, Guid PostId);

    /// <summary>Whether the post is the person's, read by id, so the commit protects the answer.</summary>
    private static async Task<bool> Owns(IRecall recall, Wish wish) => await
        recall.Entity<Post>(wish.PostId)
            .Match(post => post.OwnerId == wish.OwnerId, _ => false);
}
