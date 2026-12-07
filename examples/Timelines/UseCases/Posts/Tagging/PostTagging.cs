using System.Security.Cryptography;
using System.Text;
using Apia.Identity;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using OneOf;
using Timelines.UseCases.Tags;

namespace Timelines.UseCases.Posts.Tagging;

/// <summary>Labels a post of the person; the same label on the same post is one tag.</summary>
public sealed class PostTagging(IBranches branches)
    : UseCaseEnvelope<PostTagging.Wish, OneOf<Tag, NoSuchPost, Unacceptable, Stale>>(
        stale => stale,
        async (wish, answer) =>
        {
            var branch = branches.Branch();
            var owns = await new PostOwnership(branch.Recall(), wish.OwnerId)
                .Includes(wish.PostId);
            var blank = string.IsNullOrWhiteSpace(wish.Label);
            var tag = NewTag(wish);
            await branch.Save(tag);
            return await answer.When(!owns, () => new NoSuchPost(wish.PostId))
                .When(blank, () => new Unacceptable("A tag needs a label."))
                .ElseCommit(branch, tag);
        }
    )
{
    /// <summary>A person's wish to label one of their posts.</summary>
    public sealed record Wish(Guid OwnerId, Guid PostId, string Label);

    /// <summary>The tag the wish asks for, under the id of its post and label.</summary>
    private static Tag NewTag(Wish wish) =>
        new(
            new TagIdentityFromPostAndLabel()
                .Of(
                    new TagKey(wish.PostId, wish.Label)
                ),
            wish.PostId,
            wish.OwnerId,
            wish.Label
        );

    /// <summary>The pair a tag is identified by: one post carries one label once.</summary>
    private sealed record TagKey(Guid PostId, string Label);

    /// <summary>The id of a tag derived from its post and label, so that labelling twice is one tag and a racing label meets the first.</summary>
    private sealed class TagIdentityFromPostAndLabel() : IdentityEnvelope<TagKey>(
        entity =>
            new Guid(
                MD5.HashData(
                    Encoding.UTF8.GetBytes($"{entity.PostId:N}/{entity.Label}")
                )
            )
    );
}
