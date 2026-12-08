namespace Apia.Test.Shared.Seeding;

/// <summary>Answers as the given <see cref="IBelonging{T}"/> does; a class that is a composition of one wears this envelope.</summary>
public abstract class BelongingEnvelope<T> : IBelonging<T>
{
    private readonly Func<T, IPlantable> inner;

    /// <summary>Answers as the given lambda does.</summary>
    public BelongingEnvelope(Func<T, IPlantable> inner) => this.inner = inner;

    /// <summary>Answers as the one given.</summary>
    public BelongingEnvelope(IBelonging<T> inner) : this(inner.Of) { }

    public IPlantable Of(T owner) => inner(owner);
}
