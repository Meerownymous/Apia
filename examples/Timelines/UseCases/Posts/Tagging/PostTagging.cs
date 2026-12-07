using System.Security.Cryptography;
using System.Text;
using Apia;
using Apia.Identity;
using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using OneOf;
using Timelines.UseCases;
using Timelines.UseCases.Posts;
using Timelines.UseCases.Posts.ByOwnerAndTag;
using Timelines.UseCases.Posts.ByTimeline;
using Timelines.UseCases.Posts.Deletion;
using Timelines.UseCases.Posts.SharedQueries;
using Timelines.UseCases.Posts.Tagging;
using Timelines.UseCases.Tags;
using Timelines.UseCases.Tags.SharedQueries;
using Timelines.UseCases.Timelines;
using Timelines.UseCases.Timelines.ByOwner;
using Timelines.UseCases.Timelines.Creation;
using Timelines.UseCases.Timelines.Deletion;
using Timelines.UseCases.Timelines.Posting;

namespace Timelines.UseCases.Posts.Tagging;

/// <summary>Labels a post of the person; the same label on the same post is one tag.</summary>
public sealed class PostTagging(IBranches branches)
    : UseCaseEnvelope<PostTagging.Wish, OneOf<Tag, NoSuchPost, Unacceptable, Stale>>(async wish =>
    {
        var branch = branches.Branch();
        var owns = await Owns(branch.Recall(), wish);
        var tag = NewTag(wish);
        return !owns
            ? new NoSuchPost(wish.PostId)
            : string.IsNullOrWhiteSpace(wish.Label)
                ? new Unacceptable("A tag needs a label.")
                : await branch.Save(tag)
                    .Then(branch.Commit) is { Value: Stale stale }
                        ? stale
                        : tag;
    })
{
    /// <summary>A person's wish to label one of their posts.</summary>
    public sealed record Wish(Guid OwnerId, Guid PostId, string Label);

    /// <summary>Whether the post the wish names is one of the person's.</summary>
    private static async Task<bool> Owns(IRecall recall, Wish wish) => await
        recall.Vault<Post>()
            .Entity(wish.PostId)
            .Match(post => post.OwnerId == wish.OwnerId, _ => false);

    /// <summary>The tag the wish asks for, under the id of its post and label.</summary>
    private static Tag NewTag(Wish wish) =>
        new(
            new TagIdentityFromPostAndLabel()
                .Of(
                    new PostAndLabel(wish.PostId, wish.Label)
                ),
            wish.PostId,
            wish.OwnerId,
            wish.Label
        );

    /// <summary>The pair a tag is identified by: one post carries one label once.</summary>
    private sealed record PostAndLabel(Guid PostId, string Label);

    /// <summary>The id of a tag derived from its post and label, so that labelling twice is one tag and a racing label meets the first.</summary>
    private sealed class TagIdentityFromPostAndLabel() : IdentityEnvelope<PostAndLabel>(
        entity =>
            new Guid(
                MD5.HashData(
                    Encoding.UTF8.GetBytes($"{entity.PostId:N}/{entity.Label}")
                )
            )
    );
}
