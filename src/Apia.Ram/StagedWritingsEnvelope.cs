namespace Apia.Ram;

/// <summary>Staged writings that answer as the ones given.</summary>
public abstract class StagedWritingsEnvelope(IStagedWritings inner) : IStagedWritings
{
    public void Stage(IWriting writing) => inner.Stage(writing);

    public Task Publish() => inner.Publish();

    public Task Discard() => inner.Discard();
}
