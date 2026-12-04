using System.Linq.Expressions;
using OneOf;

namespace Apia.Scope;

/// <summary>
/// The rule deciding which entities of type <typeparamref name="T"/> are visible, writable and
/// deletable for a given filter value of type <typeparamref name="TFilter"/>. Every rule is stated:
/// "anything you can see, you can change" is a decision each scope writes out.
/// </summary>
public interface IScope<T, TFilter>
{
    /// <summary>Whether the given entity is visible for the given filter value.</summary>
    bool Includes(T entity, TFilter filter);

    /// <summary>Whether the given entity may be saved for the given filter value.</summary>
    bool CanWrite(T entity, TFilter filter);

    /// <summary>Whether the given entity may be removed for the given filter value.</summary>
    bool CanDelete(T entity, TFilter filter);

    /// <summary>
    /// The condition equivalent of <see cref="Includes"/>, or <see cref="None"/> when the rule cannot be
    /// expressed as one. A backend that understands conditions pushes it into its own query language,
    /// so the medium does the filtering.
    /// <para>
    /// It is stated in Apia's condition language, the same subset a caller's condition is written in,
    /// and a construct outside that language stops the read naming the construct — see
    /// <see cref="Memory.Vault.IVault{T}.Matching"/>. A rule the language cannot state is a rule this
    /// scope answers <see cref="None"/> to, which leaves <see cref="Includes"/> to apply it.
    /// </para>
    /// </summary>
    OneOf<Expression<Func<T, bool>>, None> Condition(TFilter filter);
}
