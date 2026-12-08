using Apia.Blobs;
using Apia.Memory.Branch;

namespace Timelines.UseCases.Photos;

/// <summary>Deletes the photo of any of the posts.</summary>
public sealed class PhotosOfPostsDeletion(IReadOnlyCollection<Guid> postIds) : IChange
{
    public async Task Stage(IBranch branch)
    {
        foreach (var postId in postIds)
            await branch.Delete<Blob<Photo>>(postId);
    }
}
