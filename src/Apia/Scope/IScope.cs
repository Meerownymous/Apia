using System.Linq.Expressions;
using OneOf;

namespace Apia.Scope;

/// <summary>
/// The rule deciding which entities of type T are visible, writable and deletable, such as those of the signed-in
/// user, whose id the scope carries.
/// </summary>
/// <remarks>
/// Write one rule and answer the three questions from it. Give <c>Condition</c> as well, so the backend narrows
/// the read itself.
/// </remarks>
public interface IScope<T>
{
    /// <summary>Whether the given entity is visible; an entity outside the scope reads as NotFound.</summary>
    bool Includes(T entity);

    /// <summary>Whether the given entity may be saved; a branch throws UnauthorizedAccessException when it may not.</summary>
    bool CanWrite(T entity);

    /// <summary>Whether the given entity may be removed; a branch throws UnauthorizedAccessException when it may not.</summary>
    bool CanDelete(T entity);

    /// <summary>
    /// The condition equivalent of <see cref="Includes"/> in Apia's condition language, pushed into the
    /// backend; answer <see cref="None"/> where the rule lies outside the language and <see cref="Includes"/>
    /// filters. A scope over a <see cref="Blobs.AsBlob{T}"/> type answers <see cref="None"/>, since a blob type
    /// refuses every condition read.
    /// </summary>
    OneOf<Expression<Func<T, bool>>, None> Condition();
}
