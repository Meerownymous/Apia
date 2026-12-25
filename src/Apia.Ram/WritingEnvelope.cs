namespace Apia.Ram;

/// <summary>A writing made of the given function.</summary>
public abstract class WritingEnvelope(Func<Task> inner) : IWriting
{
    /// <summary>The writing that behaves as the given one.</summary>
    public WritingEnvelope(IWriting inner) : this(inner.Write) { }

    public Task Write() => inner();
}
