namespace Apia.Ram;

/// <summary>A writing change set that answers as the one given.</summary>
public abstract class WritingChangeSetEnvelope(IWritingChangeSet inner, Func<Task> publication) : IWritingChangeSet
{
    /// <summary>The change set that answers as the one given.</summary>
    public WritingChangeSetEnvelope(IWritingChangeSet inner) : this(inner, inner.Publish)
    {
    }

    public void Stage(IWriting writing) => inner.Stage(writing);

    public Task Publish() => publication();

    public Task Discard() => inner.Discard();
}
