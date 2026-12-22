namespace Apia.Kinds;

/// <summary>Values of many kinds, one of each, each answered as its own kind.</summary>
public interface IKindValues
{
    /// <summary>
    /// The value of the kind, made from the state on first ask; asks that race may each make one, and all answer the
    /// one kept.
    /// </summary>
    TValue Value<TValue, TState>(TState state, Func<TState, TValue> stateAsValue)
        where TValue : notnull;
}
