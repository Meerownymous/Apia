using Apia.Memory;
using Apia.Memory.Scope;
using Apia.Query;
using Timelines.UseCases.Images;
using Timelines.UseCases.Posts;
using Timelines.UseCases.Tags;
using Timelines.UseCases.Timelines;
using Timelines.UseCases.Videos;

namespace Timelines.UseCases;

/// <summary>A use case that runs in the memory of one person, who does not see what others own.</summary>
public sealed class OwnedUseCase<TWish, TOutcome>(
    IMemory memory,
    Func<TWish, Guid> wishAsOwnerId,
    Func<IMemory, IUseCase<TWish, TOutcome>> memoryAsUseCase
)
    : UseCaseEnvelope<TWish, TOutcome>(wish =>
        memoryAsUseCase(
            memory.Scoped(
                OwnerScopes(
                    wishAsOwnerId(wish)
                )
            )
        ).Run(wish)
    )
{
    /// <summary>
    /// Scopes that let the owner see and change only their own timelines, posts, tags, images and videos.
    /// </summary>
    private static IScopes OwnerScopes(Guid ownerId) =>
        new JoinedScopes(
            new OwnerScopes<Timeline>(timeline => timeline.OwnerId, ownerId),
            new OwnerScopes<Post>(post => post.OwnerId, ownerId),
            new OwnerScopes<Tag>(tag => tag.OwnerId, ownerId),
            new OwnerScopes<Image>(image => image.OwnerId, ownerId),
            new OwnerScopes<Video>(video => video.OwnerId, ownerId)
        );
}
