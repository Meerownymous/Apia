namespace Apia.Kinds;

/// <summary>Values of many kinds, one of each, each answered as its own kind.</summary>
public interface IKindValues
{
    /// <summary>The value of the kind, made from the state where there is none yet.</summary>
    TValue Value<TValue, TState>(TState state, Func<TState, TValue> stateAsValue)
        where TValue : notnull;
}
