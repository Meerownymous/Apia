using Apia;
using Apia.Memory;
using Apia.Memory.Blobs;
using Eluvion.Craft;
using Eluvion.Refusal;
using OneOf;
using Timelines.UseCases.Posts;
using Tonga;

namespace Timelines.Eluvion.UseCases.Images.ByPost;

/// <summary>NoSuch if the recall has no post with the id in the wish.</summary>
public sealed class UnknownPost(IRecall recall)
    : CraftEnvelope<ImageByPost.Wish, IOptional<OneOf<IBlob<ImageByPost.ImageFormat>, NoSuch<Guid>>>>(
        new ConditionalCraft<ImageByPost.Wish, OneOf<IBlob<ImageByPost.ImageFormat>, NoSuch<Guid>>>(
            wish =>
                recall.Entities<Post>()
                    .Entity(wish.PostId)
                    .Match(_ => false, missing => true),
            wish => new NoSuch<Guid>(wish.PostId)
        )
    );
