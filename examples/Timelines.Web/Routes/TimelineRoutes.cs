using Apia.Memory.Blobs;
using Apia.Identity;
using Apia.Memory.Branch.Commit;
using Apia.Memory;
using Apia;
using OneOf;
using Timelines.UseCases.Posts.ByTimeline;
using Timelines.UseCases.Posts.SharedQueries;
using Timelines.UseCases.Posts;
using Timelines.UseCases.Timelines.ByOwner;
using Timelines.UseCases.Timelines.Creation;
using Timelines.UseCases.Timelines.Deletion;
using Timelines.UseCases.Timelines.PhotoPosting;
using Timelines.UseCases.Timelines.Posting;
using Timelines.UseCases.Timelines;
using Timelines.UseCases;
using Timelines.Web.Visitors;

namespace Timelines.Web.Routes;

/// <summary>A visitor's timelines: see them, start one, read one, post into it, post a photo into it and forget it.</summary>
public sealed class TimelineRoutes(IMemory memory, Func<DateTime> now)
    : RoutesEnvelope(application =>
        Mapped(
            application.MapGroup("/people/{person}/timelines"),
            memory,
            now
        )
    )
{
    /// <summary>Maps each route of the group onto its handler, every handler handed the memory.</summary>
    private static void Mapped(RouteGroupBuilder timelines, IMemory memory, Func<DateTime> now)
    {
        timelines.MapGet("", (string person) => Owned(memory, person));
        timelines.MapPost("", (string person, NewTimeline timeline) => Started(memory, person, timeline));
        timelines.MapGet("/{timelineId:guid}/posts", (string person, Guid timelineId) => Listed(memory, person, timelineId));
        timelines.MapPost("/{timelineId:guid}/posts", (string person, Guid timelineId, NewPost post) => Posted(memory, now, person, timelineId, post));
        timelines.MapPost("/{timelineId:guid}/photos", (string person, Guid timelineId, string caption, HttpRequest request) => PhotoPosted(memory, now, person, timelineId, caption, request));
        timelines.MapDelete("/{timelineId:guid}", (string person, Guid timelineId) => Forgotten(memory, person, timelineId));
    }

    private static Task<IReadOnlyList<Timeline>> Owned(IMemory memory, string person) =>
        memory.OwnedUseCase(
            wish => wish.OwnerId,
            owned => new TimelinesByOwner(owned.Recall())
        )
            .Run(
                new(
                    Id(person)
                )
            );

    private static Task<IResult> Started(IMemory memory, string person, NewTimeline timeline) =>
        memory.OwnedUseCase(
            wish => wish.OwnerId,
            owned => new TimelineCreation(owned.Branches())
        )
            .Run(
                new(
                    Id(person),
                    timeline.Title
                )
            )
            .Match(
                started => Results.Ok(started),
                unacceptable => Results.BadRequest(unacceptable),
                _ => Results.Conflict()
            );

    private static Task<IResult> Listed(IMemory memory, string person, Guid timelineId) =>
        memory.OwnedUseCase(
            wish => wish.OwnerId,
            owned => new PostsByTimeline(owned.Recall())
        )
            .Run(
                new(
                    Id(person),
                    timelineId
                )
            )
            .Match(
                posts => Results.Ok(posts),
                _ => Results.NotFound()
            );

    private static Task<IResult> Posted(IMemory memory, Func<DateTime> now, string person, Guid timelineId, NewPost post) =>
        memory.OwnedUseCase(
            wish => wish.OwnerId,
            owned => new TimelinePosting(owned.Branches(), now)
        )
            .Run(
                new(
                    Id(person),
                    timelineId,
                    post.Kind,
                    post.Content
                )
            )
            .Match(
                posted => Results.Ok(posted),
                _ => Results.NotFound(),
                unacceptable => Results.BadRequest(unacceptable),
                _ => Results.Conflict()
            );

    /// <summary>The photo whose picture is the request's body, streamed into the memory as it arrives.</summary>
    private static Task<IResult> PhotoPosted(IMemory memory, Func<DateTime> now, string person, Guid timelineId, string caption, HttpRequest request) =>
        memory.OwnedUseCase(
            wish => wish.OwnerId,
            owned =>
                new TimelinePhotoPosting(
                    owned.Branches(),
                    now,
                    new GivenContent(request.Body)
                )
        )
            .Run(
                new(
                    Id(person),
                    timelineId,
                    caption,
                    request.ContentType ?? string.Empty
                )
            )
            .Match(
                posted => Results.Ok(posted),
                _ => Results.NotFound(),
                unacceptable => Results.BadRequest(unacceptable),
                _ => Results.Conflict()
            );

    private static Task<IResult> Forgotten(IMemory memory, string person, Guid timelineId) =>
        memory.OwnedUseCase(
            wish => wish.OwnerId,
            owned => new TimelineDeletion(owned.Branches())
        )
            .Run(
                new(
                    Id(person),
                    timelineId
                )
            )
            .Match(
                _ => Results.NoContent(),
                _ => Results.NotFound(),
                _ => Results.Conflict()
            );

    private static Guid Id(string person) =>
        new VisitorIdentity()
            .Of(
                new Visitor(person)
            );

    /// <summary>The title of a timeline to start.</summary>
    private sealed record NewTimeline(string Title);

    /// <summary>The kind and the content of a post to make.</summary>
    private sealed record NewPost(PostKind Kind, string Content);
}
