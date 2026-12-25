using System.Linq.Expressions;

namespace Apia.Memory.Entities;

/// <summary>Whether a condition stays within Apia's condition language.</summary>
public sealed class IsInLanguage<T>(Expression<Func<T, bool>> condition)
    : FactEnvelope(() =>
        // LanguageHeldCondition gives back the same condition if the language has all of it.
        ReferenceEquals(
            new LanguageHeldCondition<T>(
                condition,
                _ =>
                    new AlwaysTrue<T>()
                        .Statement()
            ).Statement(),
            condition
        )
    );
