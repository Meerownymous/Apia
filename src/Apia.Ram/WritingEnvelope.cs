namespace Apia.Ram;

/// <summary>Answers as the given <see cref="IWriting"/> does; a class that is a composition of one wears this envelope.</summary>
public abstract class WritingEnvelope(Func<Task> inner) : IWriting
{
    /// <summary>Answers as the one given.</summary>
    public WritingEnvelope(IWriting inner) : this(inner.Write) { }

    public Task Write() => inner();
}
