using Apia.Memory.Branch.Commit;

namespace Apia.Ram;

/// <summary>Staged writings that answer as the ones given.</summary>
public abstract class StagedWritingsEnvelope : IStagedWritings
{
    private readonly IStagedWritings inner;

    /// <summary>The staged writings that answer as the ones given.</summary>
    public StagedWritingsEnvelope(IStagedWritings inner) => this.inner = inner;

    public void Stage(IWriting writing) => inner.Stage(writing);

    public Task Publish() => inner.Publish();

    public Task Discard() => inner.Discard();
}
