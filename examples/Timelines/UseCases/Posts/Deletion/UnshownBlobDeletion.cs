using Apia;
using Apia.Memory.Blobs;
using Apia.Memory.Branch;
using OneOf.Types;
using Timelines.UseCases.Images;
using Timelines.UseCases.Posts.SharedQueries;
using Timelines.UseCases.Videos;

namespace Timelines.UseCases.Posts.Deletion;

/// <summary>Deletes the images and videos of these posts that no other post shows.</summary>
public sealed class UnshownBlobDeletion(IBranch branch)
    : UseCaseEnvelope<IReadOnlyCollection<Post>, Success>(async forgottenPosts =>
    {
        await foreach (var content in
            branch.Aggregate(new UnshownContentsQuery(forgottenPosts))
        )
            await (
                content.Kind == ContentKind.Image
                    ? branch.Delete<IBlob<Image>>(content.BlobId)
                    : branch.Delete<IBlob<Video>>(content.BlobId)
            );
        return new Success();
    });
