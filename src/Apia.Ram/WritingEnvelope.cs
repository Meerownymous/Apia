namespace Apia.Ram;

/// <summary>Writing made of a function.</summary>
public abstract class WritingEnvelope(Func<Task> inner) : IWriting
{
    /// <summary>Writing that behaves like the given one.</summary>
    public WritingEnvelope(IWriting inner) : this(inner.Write) { }

    public Task Write() => inner();
}
