using System.Linq.Expressions;

namespace Apia.Memory.Entities;

/// <summary>The fact that Apia's condition language holds every construct of the condition.</summary>
public sealed class IsInLanguage<T>(Expression<Func<T, bool>> condition)
    : FactEnvelope(() =>
        // A condition the language holds comes back as it is.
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
