namespace Apia.Kinds;

/// <summary>Values of many kinds, each made on first ask and kept under its own kind: the one place that casts one back.</summary>
public sealed class KeptKindValues : IKindValues
{
    // Most of these maps are made for each read or branch and hold a kind or two. A list that is replaced by a longer
    // copy as it grows reads them without a lock, and costs a tenth of the bytes of a ConcurrentDictionary. Its one
    // slot holds the latest list.
    private readonly (Type Kind, object Value)[][] kept = [[]];

    public TValue Value<TValue, TState>(TState state, Func<TState, TValue> stateAsValue)
        where TValue : notnull =>
        Found(
            Volatile.Read(ref kept[0]),
            state,
            stateAsValue
        );

    /// <summary>The value kept under its kind in the list, or the one made from the state and kept.</summary>
    private TValue Found<TValue, TState>((Type Kind, object Value)[] values, TState state, Func<TState, TValue> stateAsValue)
        where TValue : notnull
    {
        var place = Place(values, typeof(TValue));
        return place < values.Length
            // The list files each value under its own kind, so a value read back is always of the kind asked.
#pragma warning disable STRICT1021
            ? (TValue)values[place].Value
#pragma warning restore STRICT1021
            : Added(
                values,
                stateAsValue(state)
            );
    }

    /// <summary>The made value, kept where the list is still the one it was sought in, the value kept first otherwise.</summary>
    private TValue Added<TValue>((Type Kind, object Value)[] sought, TValue made)
        where TValue : notnull =>
        Interlocked.CompareExchange(
            ref kept[0],
            Grown(
                sought,
                (typeof(TValue), made)
            ),
            sought
        ) == sought
            ? made
            : Found(
                Volatile.Read(ref kept[0]),
                made,
                static made => made
            );

    /// <summary>The place of the kind among the values, or their count where none of them has it.</summary>
    private static int Place((Type Kind, object Value)[] values, Type kind)
    {
        var place = 0;
        while (place < values.Length && values[place].Kind != kind)
            place++;
        return place;
    }

    /// <summary>A copy of the values, one longer, with the given value last.</summary>
    private static (Type Kind, object Value)[] Grown((Type Kind, object Value)[] values, (Type Kind, object Value) value)
    {
        var grown = new (Type Kind, object Value)[values.Length + 1];
        values.CopyTo(grown, 0);
        grown[values.Length] = value;
        return grown;
    }
}
