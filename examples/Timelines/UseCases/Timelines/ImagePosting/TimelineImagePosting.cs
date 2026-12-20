using Apia;
using Apia.Memory;
using Apia.Memory.Blobs;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using OneOf;
using Timelines.UseCases.Images;
using Timelines.UseCases.Posts;

namespace Timelines.UseCases.Timelines.ImagePosting;

/// <summary>Posts the given picture into a timeline of the person, as the image that a post with the caption shows.</summary>
public sealed class TimelineImagePosting(IMemorizing memorizing, Func<DateTime> now, IContent picture)
    : UseCaseEnvelope<TimelineImagePosting.Wish, OneOf<Post, NoSuchTimeline, Unacceptable, Stale>>(async (wish, answer) =>
    {
        var branch = memorizing.NewBranch();
        var known = await branch.Recall()
            .Entities<Timeline>()
            .Entity(wish.TimelineId)
            .Match(timeline => true, _ => false);
        var image = NewImage(wish, picture);
        var post = NewPost(wish, image.Details().ImageId, now);
        return await answer.Require(known, () => new NoSuchTimeline(wish.TimelineId))
            .Require(
                Acceptable(wish),
                () => Refusal(wish)
            ).Then(async () =>
            {
                await branch.Save(post);
                await branch.Save(image);
                // Match cannot infer its result from these cases.
#pragma warning disable STRICT1022
                return await branch.Commit() is { Value: Stale stale } ? stale : post;
#pragma warning restore STRICT1022
            });
    })
{
    /// <summary>A person's wish to remember a picture with its caption in one of their timelines.</summary>
    public sealed record Wish(Guid OwnerId, Guid TimelineId, string Caption, string MediaType);

    /// <summary>Why the picture of the wish cannot be remembered.</summary>
    private static Unacceptable Refusal(Wish wish) =>
        new($"An image cannot be remembered from raw data in {wish.MediaType}.");

    /// <summary>The post the wish asks for, showing the image and posted at this moment.</summary>
    private static Post NewPost(Wish wish, Guid imageId, Func<DateTime> now) =>
        new(
            Guid.NewGuid(),
            wish.TimelineId,
            wish.OwnerId,
            PostKind.Text,
            wish.Caption,
            now(),
            new PostContent(ContentKind.Image, imageId)
        );

    /// <summary>The image of the wish, its picture the given one.</summary>
    private static IBlob<Image> NewImage(Wish wish, IContent picture) =>
        new AsBlob<Image>(
            new Image(Guid.NewGuid(), wish.OwnerId, wish.MediaType),
            picture
        );

    /// <summary>Whether the raw data is in a media type of a picture that a browser shows without running anything.</summary>
    private static bool Acceptable(Wish wish) =>
        wish.MediaType is "image/jpeg" or "image/png" or "image/gif" or "image/webp" or "image/avif";
}
