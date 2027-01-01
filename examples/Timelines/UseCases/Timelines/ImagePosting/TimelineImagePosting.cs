using Apia;
using Apia.Memory;
using Apia.Memory.Blobs;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using OneOf;
using OneOf.Types;
using Replycate;
using Timelines.UseCases.Images;
using Timelines.UseCases.Posts;

namespace Timelines.UseCases.Timelines.ImagePosting;

/// <summary>Posts a picture with a caption to a person's timeline.</summary>
public sealed class TimelineImagePosting(IMemorizing memorizing, Func<DateTime> now, IContent picture)
    : UseCaseEnvelope<TimelineImagePosting.Wish, OneOf<Success, NoSuchTimeline, Unacceptable, Conflict>>(async (wish, answer) =>
    {
        var branch = memorizing.NewBranch();
        var known = await branch.Recall()
            .Entities<Timeline>()
            .Entity(wish.TimelineId)
            .Match(timeline => true, _ => false);
        var image = new Image(Guid.NewGuid(), wish.OwnerId, wish.MediaType);
        var post = NewPost(wish, image.ImageId, now);
        return await answer.Require(known, () => new NoSuchTimeline(wish.TimelineId))
            .Require(
                IsSafeImage(wish),
                () => Refusal(wish)
            ).Then(async () =>
            {
                await branch.Save(post);
                await branch.SaveBlob(image, picture);
                return await branch.Commit() is { Value: Stale }
                    ? new Conflict("The timeline changed in the meantime. Try again.")
                    : new Success();
            });
    })
{
    /// <summary>Wish to post a picture with a caption.</summary>
    public sealed record Wish(Guid OwnerId, Guid TimelineId, string Caption, string MediaType);

    private static Unacceptable Refusal(Wish wish) =>
        new($"An image cannot be remembered from raw data in {wish.MediaType}.");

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

    private static bool IsSafeImage(Wish wish) =>
        wish.MediaType is "image/jpeg" or "image/png" or "image/gif" or "image/webp" or "image/avif";
}
