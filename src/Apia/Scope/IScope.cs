using System.Linq.Expressions;
using OneOf;

namespace Apia.Scope;

/// <summary>
/// The rule deciding which entities of type T are visible, writable and deletable for a filter value, such as
/// the signed-in user's id.
/// </summary>
/// <remarks>
/// Write one rule and answer the three questions from it. Give <c>Condition</c> as well, so the backend narrows
/// the read itself.
/// </remarks>
public interface IScope<T, TFilter>
{
    /// <summary>
    /// Whether the given entity is visible for the given filter value; an entity outside the scope reads as
    /// NotFound.
    /// </summary>
    bool Includes(T entity, TFilter filter);

    /// <summary>
    /// Whether the given entity may be saved for the given filter value; a branch throws
    /// UnauthorizedAccessException when it may not.
    /// </summary>
    bool CanWrite(T entity, TFilter filter);

    /// <summary>
    /// Whether the given entity may be removed for the given filter value; a branch throws
    /// UnauthorizedAccessException when it may not.
    /// </summary>
    bool CanDelete(T entity, TFilter filter);

    /// <summary>
    /// The condition equivalent of <see cref="Includes"/> in Apia's condition language, pushed into the
    /// backend; answer <see cref="None"/> where the rule lies outside the language and <see cref="Includes"/>
    /// filters. A scope over a <see cref="Blobs.AsBlob{T}"/> type answers <see cref="None"/>, since a blob type
    /// refuses every condition read.
    /// </summary>
    OneOf<Expression<Func<T, bool>>, None> Condition(TFilter filter);
}
