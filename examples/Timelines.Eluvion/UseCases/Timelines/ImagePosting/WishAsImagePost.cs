using Eluvion.Craft;
using Timelines.UseCases.Images;
using Timelines.UseCases.Posts;

namespace Timelines.Eluvion.UseCases.Timelines.ImagePosting;

/// <summary>Post with a new image, posted now.</summary>
public sealed class WishAsImagePost(Func<DateTime> now) : CraftEnvelope<TimelineImagePosting.Wish, ImagePost>(wish =>
{
    var imageId = Guid.NewGuid();
    return new ImagePost(
        new Post(
            Guid.NewGuid(),
            wish.TimelineId,
            wish.OwnerId,
            PostKind.Text,
            wish.Caption,
            now(),
            new PostContent(ContentKind.Image, imageId)
        ),
        new Image(imageId, wish.OwnerId, wish.MediaType)
    );
});
