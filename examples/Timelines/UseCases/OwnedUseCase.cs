using Apia.Memory;
using Apia.Memory.Scope;
using Apia.Query;
using Timelines.UseCases.Images;
using Timelines.UseCases.Posts;
using Timelines.UseCases.Tags;
using Timelines.UseCases.Timelines;
using Timelines.UseCases.Videos;

namespace Timelines.UseCases;

/// <summary>Use case that runs in one person's memory, where they don't see what others own.</summary>
public sealed class OwnedUseCase<TWish, TOutcome>(
    IMemory memory,
    Func<TWish, Guid> wishAsOwnerId,
    Func<IMemory, IUseCase<TWish, TOutcome>> memoryAsUseCase
)
    : UseCaseEnvelope<TWish, TOutcome>(wish =>
        memoryAsUseCase(
            memory.Scoped(
                OwnerScopes(wishAsOwnerId(wish))
            )
        ).Run(wish)
    )
{
    private static IScopes OwnerScopes(Guid ownerId) =>
        new JoinedScopes(
            new OwnerScopes<Timeline>(timeline => timeline.OwnerId, ownerId),
            new OwnerScopes<Post>(post => post.OwnerId, ownerId),
            new OwnerScopes<Tag>(tag => tag.OwnerId, ownerId),
            new OwnerScopes<Image>(image => image.OwnerId, ownerId),
            new OwnerScopes<Video>(video => video.OwnerId, ownerId)
        );
}

/// <summary>Method that wraps a use case.</summary>
// Example: <c>memory.OwnedUseCase(wish => wish.OwnerId, owned => new PostTagging(owned.Memorizing()))</c>.
public static partial class UseCaseSmarts
{
    /// <summary>Use case that runs in this memory as the person named in the wish.</summary>
    public static IUseCase<TWish, TOutcome> OwnedUseCase<TWish, TOutcome>(
        this IMemory memory,
        Func<TWish, Guid> wishAsOwnerId,
        Func<IMemory, IUseCase<TWish, TOutcome>> memoryAsUseCase
    ) =>
        new OwnedUseCase<TWish, TOutcome>(memory, wishAsOwnerId, memoryAsUseCase);
}
