using OneOf;

namespace Apia.File;

/// <summary>Answers as the given <see cref="IPublication"/> does; a class that is a composition of one wears this envelope.</summary>
public abstract class PublicationEnvelope : IPublication
{
    private readonly IPublication inner;

    /// <summary>Answers as the one given.</summary>
    public PublicationEnvelope(IPublication inner) => this.inner = inner;

    public void Stage(IEnumerable<OneOf<PendingMove, Erasure, Leftover, SavedEntity, RemovedEntity>> steps) => inner.Stage(steps);

    public Task Publish() => inner.Publish();

    public Task Discard() => inner.Discard();

    public Task Resume() => inner.Resume();

    public Task<LogState> Logged() => inner.Logged();
}
