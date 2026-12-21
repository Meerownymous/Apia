using System.Collections.Concurrent;

namespace Apia.Kinds;

/// <summary>Values of many kinds, each made on first ask and kept under its own kind: the one place that casts one back.</summary>
public sealed class KeptKindValues(ConcurrentDictionary<Type, object> values) : IKindValues
{
    /// <summary>Kept values, none made yet.</summary>
    public KeptKindValues()
        : this(new ConcurrentDictionary<Type, object>())
    {
    }

    public TValue Value<TValue, TState>(TState state, Func<TState, TValue> stateAsValue)
        where TValue : notnull =>
        // The map files each value under its own kind, so a value read back is always of the kind asked.
#pragma warning disable STRICT1021
        (TValue)values.GetOrAdd(
            typeof(TValue),
            static (_, asked) => asked.StateAsValue(asked.State),
            (State: state, StateAsValue: stateAsValue)
        );
#pragma warning restore STRICT1021
}
