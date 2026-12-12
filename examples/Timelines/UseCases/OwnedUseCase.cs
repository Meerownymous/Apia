using Apia.Memory;
using Apia.Query;
using Apia.Memory.Blobs;
using Apia.Memory.Scope;
using Timelines.UseCases.Photos;
using Timelines.UseCases.Posts;
using Timelines.UseCases.Tags;
using Timelines.UseCases.Timelines;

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
    /// <summary>Timelines, posts and tags, each visible and writable for this owner alone, and photos open to everyone.</summary>
    private static IScopes OwnerScopes(Guid ownerId) =>
        new EmptyScopes()
            // A photo names no owner; the post it belongs to, saved and deleted beside it, holds the owner to theirs.
            .With(
                new UnrestrictedScope<AsBlob<Photo>>()
            )
            .With(
                new OwnerScope<Timeline>(timeline => timeline.OwnerId, ownerId)
            )
            .With(
                new OwnerScope<Post>(post => post.OwnerId, ownerId)
            )
            .With(
                new OwnerScope<Tag>(tag => tag.OwnerId, ownerId)
            );
}
