using OneOf;

namespace Apia.Kinds;

/// <summary>One value for each kind, such as one store for each kind of entity.</summary>
// A kind is a type of C#.
public interface IKindValues
{
    /// <summary>The value of the kind, made from the state on first use and then kept.</summary>
    // Two calls at once may each make a value. One value is kept, and both calls get it.
    TValue Value<TValue, TState>(TState state, Func<TState, TValue> stateAsValue)
        where TValue : notnull;

    /// <summary>The value kept for the kind, or <see cref="None"/> if there is none yet.</summary>
    OneOf<TValue, None> KeptValue<TValue>()
        where TValue : notnull;
}
