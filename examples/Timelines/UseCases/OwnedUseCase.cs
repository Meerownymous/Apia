using Apia.Memory;
using Apia.Query;
using Apia.Scope;
using Timelines.UseCases.Posts;
using Timelines.UseCases.Tags;
using Timelines.UseCases.Timelines;

namespace Timelines.UseCases;

/// <summary>A use case that runs in the memory of the person who wishes it, where whatever another person owns reads as missing.</summary>
public sealed class OwnedUseCase<TWish, TOutcome>(
    IMemory memory,
    Func<TWish, Guid> owner,
    Func<IMemory, IUseCase<TWish, TOutcome>> useCase
)
    : UseCaseEnvelope<TWish, TOutcome>(wish =>
        useCase(
            new ScopedMemory<Guid>(
                memory,
                new EmptyWarps(),
                OwnerScopes(),
                owner(wish)
            )
        )
            .Run(wish)
    )
{
    /// <summary>Timelines, posts and tags, each visible and writable for its owner alone.</summary>
    private static IScopes<Guid> OwnerScopes() =>
        new EmptyScopes<Guid>()
            .With(
                new OwnerScope<Timeline>(timeline => timeline.OwnerId)
            )
            .With(
                new OwnerScope<Post>(post => post.OwnerId)
            )
            .With(
                new OwnerScope<Tag>(tag => tag.OwnerId)
            );
}
