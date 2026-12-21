using OneOf;

namespace Apia.Kinds;

/// <summary>The own kind, compared with the kind asked on each ask: the one place that casts an own value to it.</summary>
public sealed class ComparedOwnKind<TOwn> : IOwnKind<TOwn>
    where TOwn : notnull
{
    public TValue Value<TValue, TState>(TState state, Func<TState, TOwn> stateAsOwn, Func<TState, TValue> stateAsOther) =>
        typeof(TValue) == typeof(TOwn)
            ? As<TValue>(
                stateAsOwn(state)
            )
            : stateAsOther(state);

    public OneOf<TValue, None> Answer<TValue, TState>(
        TState state,
        Func<TState, TOwn> stateAsOwn,
        Func<TState, OneOf<TValue, None>> stateAsOther
    ) =>
        typeof(TValue) == typeof(TOwn)
            ? As<TValue>(
                stateAsOwn(state)
            )
            : stateAsOther(state);

    /// <summary>The own value as the kind asked, which the caller found to be the same.</summary>
    private static TValue As<TValue>(TOwn own) =>
        // Both callers compared the two kinds first, so the cast cannot fail.
#pragma warning disable STRICT1021
        (TValue)(object)own;
#pragma warning restore STRICT1021
}
