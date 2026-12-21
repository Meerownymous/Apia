using System.Runtime.CompilerServices;

namespace Apia.Kinds;

/// <summary>Values of many kinds, one kept for each: the one place that casts a value back to its kind.</summary>
public sealed class KeptKindValues : IKindValues
{
    // Up to four kinds a list read from the front finds one as fast as a table by hash, and takes no free places.
    private const int LISTED_KINDS = 4;
    // A table by hash keeps at least half of its places free, so a search ends after a step or two.
    private const int FEWEST_PLACES = 16;
    // An ask that adds a value replaces the values by a copy, so a read takes no lock. The one slot holds the latest.
    private readonly (Type Kind, object Value)[][] kept = [[]];

    public TValue Value<TValue, TState>(TState state, Func<TState, TValue> stateAsValue)
        where TValue : notnull =>
        Found(
            Volatile.Read(ref kept[0]),
            state,
            stateAsValue
        );

    /// <summary>The value of its kind among the values, or the one made from the state where they hold none.</summary>
    private TValue Found<TValue, TState>((Type Kind, object Value)[] values, TState state, Func<TState, TValue> stateAsValue)
        where TValue : notnull
    {
        var place = Place(values, typeof(TValue));
        return place < values.Length
            // The values are kept each under its own kind, so a value read back is always of the kind asked.
#pragma warning disable STRICT1021
            ? (TValue)values[place].Value
#pragma warning restore STRICT1021
            : Added(
                values,
                stateAsValue(state)
            );
    }

    /// <summary>The made value where it is the first of its kind, the value kept before it otherwise.</summary>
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

    /// <summary>The place of the kind among the values, or their length where none of them has it.</summary>
    private static int Place((Type Kind, object Value)[] values, Type kind) =>
        values.Length <= LISTED_KINDS
            ? ListedPlace(values, kind)
            : HashedPlace(values, kind);

    /// <summary>The place of the kind in a list, or its length where no value has the kind.</summary>
    private static int ListedPlace((Type Kind, object Value)[] values, Type kind)
    {
        var place = 0;
        while (place < values.Length && values[place].Kind != kind)
            place++;
        return place;
    }

    /// <summary>The place of the kind in a table by hash, or its length where no value has the kind.</summary>
    private static int HashedPlace((Type Kind, object Value)[] values, Type kind)
    {
        var place = OpenPlace(values, kind);
        return values[place].Kind == kind ? place : values.Length;
    }

    /// <summary>The place of the kind in a table by hash, or the free place it would take.</summary>
    private static int OpenPlace((Type Kind, object Value)[] values, Type kind)
    {
        var place = Hash(kind, values.Length);
        while (values[place].Kind != kind && values[place].Kind != typeof(void))
            place = (place + 1) & (values.Length - 1);
        return place;
    }

    /// <summary>The values with one more: a list one longer, or a table by hash beyond a few kinds.</summary>
    private static (Type Kind, object Value)[] Grown((Type Kind, object Value)[] values, (Type Kind, object Value) value) =>
        values.Length < LISTED_KINDS
            ? [.. values, value]
            : Hashed(
                [
                    .. values.Where(kept => kept.Kind != typeof(void)),
                    value
                ]
            );

    /// <summary>A table of the values by the hash of their kind, at least half of its places free.</summary>
    private static (Type Kind, object Value)[] Hashed(IReadOnlyList<(Type Kind, object Value)> values)
    {
        var length = FEWEST_PLACES;
        while (length < 2 * values.Count)
            length *= 2;
        // A free place holds the kind void, which no value has.
        var table = Enumerable.Repeat<(Type Kind, object Value)>((typeof(void), typeof(void)), length)
            .ToArray();
        foreach (var value in values)
            table[OpenPlace(table, value.Kind)] = value;
        return table;
    }

    /// <summary>The first place of the kind in a table of the given length, a power of two.</summary>
    private static int Hash(Type kind, int length) => RuntimeHelpers.GetHashCode(kind) & (length - 1);
}
