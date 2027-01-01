using Apia.Memory.Branch;
using Eluvion.Effect;
using Timelines.UseCases.Posts;
using Timelines.UseCases.Posts.Deletion;

namespace Timelines.Eluvion.UseCases.Posts;

/// <summary>Effect that stages the images and videos of the posts to be deleted, unless another post shows them.</summary>
public sealed class BlobDeletionsInBranch(IBranch branch) : EffectEnvelope<Post[]>(posts =>
    new UnshownBlobDeletion(branch)
        .Run(posts)
);
