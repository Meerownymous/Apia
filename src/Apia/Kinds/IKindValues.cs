using OneOf;

namespace Apia.Kinds;

/// <summary>One value for each kind.</summary>
// A kind is the C# type of the value.
public interface IKindValues
{
    /// <summary>Value of the kind, made from the state on first use, then kept.</summary>
    // Two calls at once may each make a value. One is kept, and both calls get it.
    TValue Value<TValue, TState>(TState state, Func<TState, TValue> stateAsValue)
        where TValue : notnull;

    /// <summary>Value kept for the kind, or <see cref="None"/>.</summary>
    OneOf<TValue, None> KeptValue<TValue>()
        where TValue : notnull;
}
