using System.Linq.Expressions;
using OneOf;

namespace Apia.Scope;

/// <summary>The rule deciding which entities of type T are visible, writable and deletable for a filter value.</summary>
public interface IScope<T, TFilter>
{
    /// <summary>Whether the given entity is visible for the given filter value.</summary>
    bool Includes(T entity, TFilter filter);

    /// <summary>Whether the given entity may be saved for the given filter value.</summary>
    bool CanWrite(T entity, TFilter filter);

    /// <summary>Whether the given entity may be removed for the given filter value.</summary>
    bool CanDelete(T entity, TFilter filter);

    /// <summary>
    /// The condition equivalent of <see cref="Includes"/> in Apia's condition language, pushed into the backend, or
    /// <see cref="None"/> to leave the filtering to <see cref="Includes"/>.
    /// </summary>
    OneOf<Expression<Func<T, bool>>, None> Condition(TFilter filter);
}
