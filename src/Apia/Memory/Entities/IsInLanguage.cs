using System.Linq.Expressions;

namespace Apia.Memory.Entities;

/// <summary>The fact that a condition uses only what Apia's condition language has.</summary>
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
