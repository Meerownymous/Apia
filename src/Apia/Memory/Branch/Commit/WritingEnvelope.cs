namespace Apia.Memory.Branch.Commit;

/// <summary>Answers as the given <see cref="IWriting"/> does; a class that is a composition of one wears this envelope.</summary>
public abstract class WritingEnvelope : IWriting
{
    private readonly Func<Task> inner;

    /// <summary>Answers as the given lambda does.</summary>
    public WritingEnvelope(Func<Task> inner) => this.inner = inner;

    /// <summary>Answers as the one given.</summary>
    public WritingEnvelope(IWriting inner) : this(inner.Write) { }

    public Task Write() => inner();
}
