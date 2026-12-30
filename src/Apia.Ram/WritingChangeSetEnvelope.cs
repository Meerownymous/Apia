namespace Apia.Ram;

/// <summary>Change set made of functions.</summary>
public abstract class WritingChangeSetEnvelope(Action<IWriting> stage, Func<Task> publish, Func<Task> discard) : IWritingChangeSet
{
    /// <summary>Change set that behaves like the given one.</summary>
    public WritingChangeSetEnvelope(IWritingChangeSet inner) : this(inner.Stage, inner.Publish, inner.Discard)
    {
    }

    public void Stage(IWriting writing) => stage(writing);

    public Task Publish() => publish();

    public Task Discard() => discard();
}
