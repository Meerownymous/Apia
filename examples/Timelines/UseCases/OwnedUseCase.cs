using Apia.Memory;
using Apia.Memory.Scope;
using Apia.Query;
using Timelines.UseCases.Images;
using Timelines.UseCases.Posts;
using Timelines.UseCases.Tags;
using Timelines.UseCases.Timelines;
using Timelines.UseCases.Videos;

namespace Timelines.UseCases;

/// <summary>A use case that runs in the memory of the person who wishes it, where whatever another person owns reads as missing.</summary>
public sealed class OwnedUseCase<TWish, TOutcome>(
    IMemory memory,
    Func<TWish, Guid> wishAsOwnerId,
    Func<IMemory, IUseCase<TWish, TOutcome>> memoryAsUseCase
)
    : UseCaseEnvelope<TWish, TOutcome>(wish =>
        memoryAsUseCase(
            new ScopedMemory(
                memory,
                new EmptyWarps(),
                OwnerScopes(
                    wishAsOwnerId(wish)
                )
            )
        )
            .Run(wish)
    )
{
    /// <summary>Timelines, posts, tags, images and videos, each visible and writable for this owner alone.</summary>
    private static IScopes OwnerScopes(Guid ownerId) =>
        new EmptyScopes()
            .With(
                new OwnerScope<Timeline>(timeline => timeline.OwnerId, ownerId)
            )
            .With(
                new OwnerScope<Post>(post => post.OwnerId, ownerId)
            )
            .With(
                new OwnerScope<Tag>(tag => tag.OwnerId, ownerId)
            )
            .With(
                new BlobOwnerScope<Image>(image => image.OwnerId, ownerId)
            )
            .With(
                new BlobOwnerScope<Video>(video => video.OwnerId, ownerId)
            );
}
