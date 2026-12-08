using System.Security.Cryptography;
using System.Text;
using Apia;
using Apia.Identity;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using OneOf;
using Timelines.UseCases.Tags;

namespace Timelines.UseCases.Posts.Tagging;

/// <summary>Labels a post of the person; the same label on the same post is one tag.</summary>
public sealed class PostTagging(IBranches branches)
    : UseCaseEnvelope<PostTagging.Wish, OneOf<Tag, NoSuchPost, Unacceptable, Stale>>(async wish =>
    {
        var branch = branches.Branch();
        var owns = await new PostOwnership(branch.Recall(), wish.OwnerId)
            .Includes(wish.PostId);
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

    /// <summary>The tag the wish asks for.</summary>
    private static Tag NewTag(Wish wish) =>
        new(
            new TagIdentityFromPostAndLabel()
                .Of(wish),
            wish.PostId,
            wish.OwnerId,
            wish.Label
        );

    /// <summary>The id of a tag derived from its post and label, so that labelling twice is one tag and a racing label meets the first.</summary>
    private sealed class TagIdentityFromPostAndLabel() : IdentityEnvelope<Wish>(wish =>
        new Guid(
            MD5.HashData(
                Encoding.UTF8.GetBytes($"{wish.PostId:N}/{wish.Label}")
            )
        )
    );
}
