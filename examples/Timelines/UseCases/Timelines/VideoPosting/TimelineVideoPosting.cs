using Apia;
using Apia.Memory;
using Apia.Memory.Blobs;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using OneOf;
using Timelines.UseCases.Posts;
using Timelines.UseCases.Videos;

namespace Timelines.UseCases.Timelines.VideoPosting;

/// <summary>Posts a video with a caption to a person's timeline.</summary>
public sealed class TimelineVideoPosting(IMemorizing memorizing, Func<DateTime> now, IContent footage)
    : UseCaseEnvelope<TimelineVideoPosting.Wish, OneOf<TimelineVideoPosting.Posted, NoSuchTimeline, Unacceptable, Conflict>>(async (wish, answer) =>
    {
        var branch = memorizing.NewBranch();
        var known = await branch.Recall()
            .Entities<Timeline>()
            .Entity(wish.TimelineId)
            .Match(timeline => true, _ => false);
        var video = NewVideo(wish, footage);
        var post = NewPost(wish, video.Details().VideoId, now);
        return await answer.Require(known, () => new NoSuchTimeline(wish.TimelineId))
            .Require(
                IsSafeVideo(wish),
                () => Refusal(wish)
            ).Then(async () =>
            {
                await branch.Save(post);
                await branch.Save(video);
                return await branch.Commit() is { Value: Stale } ? new Conflict() : new Posted(post.PostId);
            });
    })
{
    /// <summary>Wish to post a video with a caption.</summary>
    public sealed record Wish(Guid OwnerId, Guid TimelineId, string Caption, string MediaType);

    /// <summary>Outcome: the post is in the timeline.</summary>
    public readonly record struct Posted(Guid PostId);

    private static Unacceptable Refusal(Wish wish) =>
        new($"A video cannot be remembered from raw data in {wish.MediaType}.");

    private static Post NewPost(Wish wish, Guid videoId, Func<DateTime> now) =>
        new(
            Guid.NewGuid(),
            wish.TimelineId,
            wish.OwnerId,
            PostKind.Text,
            wish.Caption,
            now(),
            new PostContent(ContentKind.Video, videoId)
        );

    private static IBlob<Video> NewVideo(Wish wish, IContent footage) =>
        new AsBlob<Video>(
            new Video(Guid.NewGuid(), wish.OwnerId, wish.MediaType),
            footage
        );

    private static bool IsSafeVideo(Wish wish) =>
        wish.MediaType is "video/mp4" or "video/webm" or "video/ogg" or "video/quicktime";
}
