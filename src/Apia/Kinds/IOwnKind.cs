using OneOf;

namespace Apia.Kinds;

/// <summary>A value of its own kind, answered as the kind asked where the two are the same.</summary>
public interface IOwnKind<TOwn>
    where TOwn : notnull
{
    /// <summary>The own value where the kind asked is the own one, the other value otherwise.</summary>
    TValue Value<TValue, TState>(TState state, Func<TState, TOwn> stateAsOwn, Func<TState, TValue> stateAsOther);

    /// <summary>The own value where the kind asked is the own one, the other answer otherwise.</summary>
    OneOf<TValue, None> Answer<TValue, TState>(
        TState state,
        Func<TState, TOwn> stateAsOwn,
        Func<TState, OneOf<TValue, None>> stateAsOther
    );
}
