using Apia.Memory;
using Apia.Memory.Blobs;
using Eluvion.Refusal;
using Eluvion.Seed;
using Eluvion.UseCase;
using OneOf;

namespace Timelines.Eluvion.UseCases.Images.ByPost;

/// <summary>First image in a post, as a blob.</summary>
public sealed class ImageByPost(IRecall recall)
    : UseCaseEnvelope<ImageByPost.Wish, OneOf<IBlob<ImageByPost.ImageFormat>, NoSuch<Guid>>>(seed =>
        seed
            .VerifiedAgainst(new UnknownPost(recall))
            .Craft(new FirstImageOfPost(recall))
    )
{
    /// <summary>Wish to see the image of a post.</summary>
    public sealed record Wish(Guid OwnerId, Guid PostId);

    /// <summary>Media type of an image's raw data.</summary>
    public sealed record ImageFormat(string MediaType);
}
