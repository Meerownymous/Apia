using Apia.Identity;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using OneOf;
using Timelines.Entities;
using Timelines.Identity;

namespace Timelines.UseCases;

/// <summary>Labels a post of the person; the same label on the same post is one tag.</summary>
public sealed class PostTagging(IBranches branches)
    : IUseCase<TagPost, OneOf<Tag, NoSuchPost, Unacceptable, Stale>>
{
    private readonly IIdentity<PostAndLabel> tagId = new TagIdFromPostAndLabel();

    public async Task<OneOf<Tag, NoSuchPost, Unacceptable, Stale>> Run(TagPost request)
    {
        var branch = branches.Branch();
        return await (await branch.Recall().Vault<Post>().Entity(request.PostId))
            .Match(
                post => post.OwnerId == request.OwnerId
                    ? Tagged(branch, request)
                    : Unknown(request),
                _ => Unknown(request));
    }

    private Task<OneOf<Tag, NoSuchPost, Unacceptable, Stale>> Tagged(IBranch branch, TagPost request)
        => string.IsNullOrWhiteSpace(request.Label)
            ? Task.FromResult<OneOf<Tag, NoSuchPost, Unacceptable, Stale>>(
                new Unacceptable("A tag needs a label."))
            : Saved(branch, Tagging(request));

    private async Task<OneOf<Tag, NoSuchPost, Unacceptable, Stale>> Saved(IBranch branch, Tag tag)
    {
        await branch.Save(tag);
        return (await branch.Commit()).Match<OneOf<Tag, NoSuchPost, Unacceptable, Stale>>(
            _ => tag,
            stale => stale);
    }

    private Tag Tagging(TagPost request)
        => new(
            tagId.Of(new PostAndLabel(request.PostId, request.Label)),
            request.PostId,
            request.OwnerId,
            request.Label);

    private static Task<OneOf<Tag, NoSuchPost, Unacceptable, Stale>> Unknown(TagPost request)
        => Task.FromResult<OneOf<Tag, NoSuchPost, Unacceptable, Stale>>(new NoSuchPost(request.PostId));
}
