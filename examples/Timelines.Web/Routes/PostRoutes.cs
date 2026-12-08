using Apia.Blobs;
using Apia.Identity;
using Apia.Memory.Branch.Commit;
using Apia.Memory;
using Apia;
using OneOf;
using Timelines.UseCases.Photos.ByPost;
using Timelines.UseCases.Photos;
using Timelines.UseCases.Posts.ByOwnerAndTag;
using Timelines.UseCases.Posts.Deletion;
using Timelines.UseCases.Posts.SharedQueries;
using Timelines.UseCases.Posts.Tagging;
using Timelines.UseCases.Posts;
using Timelines.UseCases.Tags;
using Timelines.UseCases;
using Timelines.Web.Visitors;

namespace Timelines.Web.Routes;

/// <summary>A visitor's posts across all timelines: find them by label, label one, see the picture of one and forget one.</summary>
public sealed class PostRoutes(IMemory memory) : IRoutes
{
    private readonly IIdentity<Visitor> owner = new OwnerIdentityOfVisitor();

    public void Map(IEndpointRouteBuilder application)
    {
        var posts = application.MapGroup("/people/{person}/posts");
        posts.MapGet("", Tagged);
        posts.MapPost("/{postId:guid}/tags", Labelled);
        posts.MapGet("/{postId:guid}/photo", Pictured);
        posts.MapDelete("/{postId:guid}", Forgotten);
    }

    private Task<IReadOnlyList<PostAndLabels>> Tagged(string person, string label) =>
        new PostsByOwnerAndTag(memory.Recall())
            .Run(
                new(
                    Id(person),
                    label
                )
            );

    private Task<IResult> Labelled(string person, Guid postId, NewTag tag) =>
        new OwnedUseCase<PostTagging.Wish, OneOf<Tag, NoSuchPost, Unacceptable, Stale>>(
            memory,
            wish => wish.OwnerId,
            owned => new PostTagging(owned.Branches())
        )
            .Run(
                new(
                    Id(person),
                    postId,
                    tag.Label
                )
            )
            .Match(
                labelled => Results.Ok(labelled),
                _ => Results.NotFound(),
                unacceptable => Results.BadRequest(unacceptable),
                _ => Results.Conflict()
            );

    /// <summary>The picture of the post's photo, streamed out of the memory in its own media type.</summary>
    private Task<IResult> Pictured(string person, Guid postId) =>
        new OwnedUseCase<PhotoByPost.Wish, OneOf<Blob<Photo>, NoSuchPhoto>>(
            memory,
            wish => wish.OwnerId,
            owned => new PhotoByPost(owned.Recall())
        )
            .Run(
                new(
                    Id(person),
                    postId
                )
            )
            .Match(
                photo => Results.Stream(
                    body => Copy(photo, body),
                    photo.Details().MediaType
                ),
                _ => Results.NotFound()
            );

    private Task<IResult> Forgotten(string person, Guid postId) =>
        new OwnedUseCase<PostDeletion.Wish, OneOf<Deleted, NoSuchPost, Stale>>(
            memory,
            wish => wish.OwnerId,
            owned => new PostDeletion(owned.Branches())
        )
            .Run(
                new(
                    Id(person),
                    postId
                )
            )
            .Match(
                _ => Results.NoContent(),
                _ => Results.NotFound(),
                _ => Results.Conflict()
            );

    private Guid Id(string person) =>
        owner.Of(
            new Visitor(person)
        );

    /// <summary>Copies the picture of the photo into the body of the response.</summary>
    private static async Task Copy(IBlob<Photo> photo, Stream body)
    {
        await using var picture = await photo.Stream();
        await picture.CopyToAsync(body);
    }

    /// <summary>What a visitor sends to label a post.</summary>
    private sealed record NewTag(string Label);
}
