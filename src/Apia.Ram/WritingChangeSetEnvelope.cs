namespace Apia.Ram;

/// <summary>A writing change set that answers as the one given.</summary>
public abstract class WritingChangeSetEnvelope(IWritingChangeSet inner) : IWritingChangeSet
{
    public void Stage(IWriting writing) => inner.Stage(writing);

    public Task Publish() => inner.Publish();

    public Task Discard() => inner.Discard();
}
