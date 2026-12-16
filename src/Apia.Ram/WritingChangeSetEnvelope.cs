namespace Apia.Ram;

/// <summary>A writing change set that answers as the given functions do.</summary>
public abstract class WritingChangeSetEnvelope(Action<IWriting> stage, Func<Task> publish, Func<Task> discard) : IWritingChangeSet
{
    /// <summary>The change set that answers as the one given.</summary>
    public WritingChangeSetEnvelope(IWritingChangeSet inner) : this(inner.Stage, inner.Publish, inner.Discard)
    {
    }

    public void Stage(IWriting writing) => stage(writing);

    public Task Publish() => publish();

    public Task Discard() => discard();
}
