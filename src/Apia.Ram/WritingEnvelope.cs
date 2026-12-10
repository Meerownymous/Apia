namespace Apia.Ram;

/// <summary>A writing that writes as the given function does.</summary>
public abstract class WritingEnvelope(Func<Task> inner) : IWriting
{
    /// <summary>The writing that writes as the one given.</summary>
    public WritingEnvelope(IWriting inner) : this(inner.Write) { }

    public Task Write() => inner();
}
