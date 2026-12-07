using Timelines.UseCases;
using Timelines.UseCases.Posts;
using Timelines.UseCases.Posts.ByOwnerAndTag;
using Timelines.UseCases.Posts.ByTimeline;
using Timelines.UseCases.Posts.Deletion;
using Timelines.UseCases.Posts.SharedQueries;
using Timelines.UseCases.Posts.Tagging;
using Timelines.UseCases.Tags;
using Timelines.UseCases.Tags.SharedQueries;
using Timelines.UseCases.Timelines;
using Timelines.UseCases.Timelines.ByOwner;
using Timelines.UseCases.Timelines.Creation;
using Timelines.UseCases.Timelines.Deletion;
using Timelines.UseCases.Timelines.Posting;

namespace Timelines.UseCases;

/// <summary>
/// Envelope for UseCase
/// </summary>
public abstract class UseCaseEnvelope<TRequest, TOutcome> : IUseCase<TRequest, TOutcome>
{
    private readonly Func<TRequest, Task<TOutcome>> inner;

    /// <summary>The use case that answers as the one given.</summary>
    public UseCaseEnvelope(Func<TRequest, Task<TOutcome>> inner) => this.inner = inner;

    /// <summary>The use case that answers as the one given.</summary>
    public UseCaseEnvelope(IUseCase<TRequest, TOutcome> inner) : this(inner.Run){ }

    public async Task<TOutcome> Run(TRequest request) => await inner(request);
}
