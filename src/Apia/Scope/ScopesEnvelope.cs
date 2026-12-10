using OneOf;

namespace Apia.Scope;

/// <summary>Answers as the given <see cref="IScopes{TFilter}"/> does; a class that is a composition of one wears this envelope.</summary>
public abstract class ScopesEnvelope<TFilter> : IScopes<TFilter>
{
    private readonly IScopes<TFilter> inner;

    /// <summary>Answers as the one given.</summary>
    public ScopesEnvelope(IScopes<TFilter> inner) => this.inner = inner;

    public OneOf<IScope<T, TFilter>, None> Scope<T>() => inner.Scope<T>();

    public bool Covers(Type entityType) => inner.Covers(entityType);
}
