using System.Security.Cryptography;
using System.Text;
using Apia;
using Apia.Identity;
using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using OneOf;
using Timelines.Entities;

namespace Timelines.UseCases.TaggingPost;

/// <summary>Labels a post of the person; the same label on the same post is one tag.</summary>
public sealed class PostTagging(IBranches branches)
    : UseCaseEnvelope<TagPost, OneOf<Tag, NoSuchPost, Unacceptable, Stale>>(
        new AsUseCase<TagPost, OneOf<Tag, NoSuchPost, Unacceptable, Stale>>(async request =>
        {
            var branch = branches.Branch();
            if (!await Owns(branch.Recall(), request)) return new NoSuchPost(request.PostId);
            if (string.IsNullOrWhiteSpace(request.Label)) return new Unacceptable("A tag needs a label.");
            var tag = NewTag(request);
            await branch.Save(tag);
            return await Committed(branch, tag);
        })
    )
{
    /// <summary>Whether the post the request names is one of the person's.</summary>
    private static async Task<bool> Owns(IRecall recall, TagPost request)
        => await recall.Vault<Post>().Entity(request.PostId)
            .Match(post => post.OwnerId == request.OwnerId, _ => false);

    /// <summary>The tag the request asks for, under the id of its post and label.</summary>
    private static Tag NewTag(TagPost request)
        => new(
            new TagIdFromPostAndLabel().Of(new PostAndLabel(request.PostId, request.Label)),
            request.PostId,
            request.OwnerId,
            request.Label
        );

    /// <summary>The tag once the branch is committed, or Stale.</summary>
    private static async Task<OneOf<Tag, NoSuchPost, Unacceptable, Stale>> Committed(IBranch branch, Tag tag)
        => await branch.Commit().Match(OneOf<Tag, NoSuchPost, Unacceptable, Stale> (_) => tag, stale => stale);

    /// <summary>The pair a tag is identified by: one post carries one label once.</summary>
    private sealed record PostAndLabel(Guid PostId, string Label);

    /// <summary>The id of a tag derived from its post and label, so that labelling twice is one tag and a racing label meets the first.</summary>
    private sealed class TagIdFromPostAndLabel() : IdentityEnvelope<PostAndLabel>(
        new AsIdentity<PostAndLabel>(
            entity => new Guid(MD5.HashData(Encoding.UTF8.GetBytes($"{entity.PostId:N}/{entity.Label}")))
        )
    );
}
