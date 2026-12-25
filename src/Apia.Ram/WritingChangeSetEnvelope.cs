namespace Apia.Ram;

/// <summary>A writing change set made of the given functions.</summary>
public abstract class WritingChangeSetEnvelope(Action<IWriting> stage, Func<Task> publish, Func<Task> discard) : IWritingChangeSet
{
    /// <summary>The change set that behaves as the given one.</summary>
    public WritingChangeSetEnvelope(IWritingChangeSet inner) : this(inner.Stage, inner.Publish, inner.Discard)
    {
    }

    public void Stage(IWriting writing) => stage(writing);

    public Task Publish() => publish();

    public Task Discard() => discard();
}
