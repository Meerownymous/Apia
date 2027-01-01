using Apia;
using Apia.Memory.Blobs;
using Apia.Memory.Branch;
using Eluvion.Effect;

namespace Timelines.Eluvion.UseCases.Timelines.ImagePosting;

/// <summary>Effect that stages a post and its image, with the raw data of the picture.</summary>
public sealed class ImagePostInBranch(IBranch branch, IContent picture) : EffectEnvelope<ImagePost>(async posted =>
{
    await branch.Save(posted.Post);
    await branch.SaveBlob(posted.Image, picture);
});
