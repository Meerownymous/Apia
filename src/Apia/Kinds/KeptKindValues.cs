using OneOf;

namespace Apia.Kinds;

/// <summary>One value for each kind, made once and then kept.</summary>
public sealed class KeptKindValues : IKindValues
{
    // Up to four kinds, a search through a list is as fast as one in a hash table, and a list has no unused places.
    private const int LISTED_KINDS = 4;
    // A hash table keeps at least half of its places free, so a search ends after a step or two.
    private const int FEWEST_PLACES = 16;
    // Spreads the handles of the kinds over the table, for without it they would fill neighbouring places.
    private const ulong HASH_FACTOR = 0x9E3779B97F4A7C15;
    // A read takes no lock. An add locks this array and puts its value into a free place, or replaces the values by a
    // larger copy when they are full.
    private readonly ((nint Kind, object Value)[] Values, int Count)[] kept;

    /// <summary>No values yet.</summary>
    public KeptKindValues() : this([])
    {
    }

    /// <summary>One value that is there from the start, for the kind beside it.</summary>
    // The value must be of the type that the kind names.
    public KeptKindValues((nint Kind, object Value) given) : this([given])
    {
    }

    private KeptKindValues((nint Kind, object Value)[] given)
    {
        kept = [(given, given.Length)];
    }

    public TValue Value<TValue, TState>(TState state, Func<TState, TValue> stateAsValue)
        where TValue : notnull =>
        Found(
            Volatile.Read(ref kept[0].Values),
            state,
            stateAsValue
        );

    public OneOf<TValue, None> KeptValue<TValue>()
        where TValue : notnull =>
        KeptValue<TValue>(
            Volatile.Read(ref kept[0].Values)
        );

    /// <summary>The value of the kind among the values, or None if there is none.</summary>
    private static OneOf<TValue, None> KeptValue<TValue>((nint Kind, object Value)[] values)
        where TValue : notnull
    {
        var place = Place(values, typeof(TValue).TypeHandle.Value);
        return place < values.Length
            ? AsKind<TValue>(values[place].Value)
            : new None(typeof(TValue));
    }

    /// <summary>The value of the kind among the values, or a new one made from the state.</summary>
    private TValue Found<TValue, TState>((nint Kind, object Value)[] values, TState state, Func<TState, TValue> stateAsValue)
        where TValue : notnull
    {
        // The runtime's handle identifies a kind, and a shared generic method reads it faster than the Type.
        var kind = typeof(TValue).TypeHandle.Value;
        var place = Place(values, kind);
        return AsKind<TValue>(
            place < values.Length
                ? values[place].Value
                : Kept(
                    (kind, stateAsValue(state))
                )
        );
    }

    /// <summary>The kept value, cast to its kind.</summary>
    private static TValue AsKind<TValue>(object value) =>
        // This is the only place that casts a kept value back. Each value is kept under its own kind, so the cast is
        // safe. PresetKindValues pairs a given value with its kind.
#pragma warning disable STRICT1021
        (TValue)value;
#pragma warning restore STRICT1021

    /// <summary>The value kept for the kind: the given one, or the one that another call has kept first.</summary>
    private object Kept((nint Kind, object Value) value)
    {
        // The value is made outside the lock, so a factory that asks for other values blocks no other call.
        lock (kept)
        {
            var values = kept[0].Values;
            var place = Place(values, value.Kind);
            if (place == values.Length)
            {
                kept[0].Count++;
                if (values.Length > LISTED_KINDS && 2 * kept[0].Count <= values.Length)
                    Put(values, value);
                else
                    Volatile.Write(
                        ref kept[0].Values,
                        Grown(values, value, kept[0].Count)
                    );
            }
            return place < values.Length ? values[place].Value : value.Value;
        }
    }

    /// <summary>The place of the kind among the values, or their length if none of them has it.</summary>
    private static int Place((nint Kind, object Value)[] values, nint kind) =>
        values.Length <= LISTED_KINDS
            ? ListedPlace(values, kind)
            : HashedPlace(values, kind);

    /// <summary>The place of the kind in a list, or the length of the list if no value has the kind.</summary>
    private static int ListedPlace((nint Kind, object Value)[] values, nint kind)
    {
        var place = 0;
        while (place < values.Length && values[place].Kind != kind)
            place++;
        return place;
    }

    /// <summary>The place of the kind in a hash table, or the length of the table if no value has the kind.</summary>
    private static int HashedPlace((nint Kind, object Value)[] values, nint kind)
    {
        var place = OpenPlace(values, kind);
        // An add writes the value before the kind, so a read that finds the kind also finds its value.
        return Volatile.Read(ref values[place].Kind) == kind ? place : values.Length;
    }

    /// <summary>The place of the kind in a hash table, or the free place it would take.</summary>
    private static int OpenPlace((nint Kind, object Value)[] values, nint kind)
    {
        var place = Hash(kind, values.Length);
        // The kind 0 marks a free place, for no type has the handle 0.
        while (values[place].Kind != kind && values[place].Kind != 0)
            place = (place + 1) & (values.Length - 1);
        return place;
    }

    /// <summary>The values and one more, as a longer list or, once there are many, as a hash table.</summary>
    private static (nint Kind, object Value)[] Grown(
        (nint Kind, object Value)[] values,
        (nint Kind, object Value) value,
        int count
    ) =>
        count <= LISTED_KINDS
            ? [.. values, value]
            : Hashed(values, value, count);

    /// <summary>A hash table of the values and one more, with at least half of its places free.</summary>
    private static (nint Kind, object Value)[] Hashed(
        (nint Kind, object Value)[] values,
        (nint Kind, object Value) value,
        int count
    )
    {
        var length = FEWEST_PLACES;
        while (length < 2 * count)
            length *= 2;
        var table = new (nint Kind, object Value)[length];
        foreach (var known in values)
            if (known.Kind != 0)
                Put(table, known);
        Put(table, value);
        return table;
    }

    /// <summary>Puts the value into its free place of the table.</summary>
    private static void Put((nint Kind, object Value)[] table, (nint Kind, object Value) value)
    {
        var place = OpenPlace(table, value.Kind);
        table[place].Value = value.Value;
        Volatile.Write(ref table[place].Kind, value.Kind);
    }

    /// <summary>The first place to look for the kind in a hash table, whose length is a power of two.</summary>
    private static int Hash(nint kind, int length) => (int)(((ulong)kind * HASH_FACTOR) >> 40) & (length - 1);
}
