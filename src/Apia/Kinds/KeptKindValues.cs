using OneOf;

namespace Apia.Kinds;

/// <summary>Values of many kinds, each kept under its own kind and answered to every ask.</summary>
public sealed class KeptKindValues : IKindValues
{
    // Up to four kinds a list read from the front finds one as fast as a table by hash, and takes no free places.
    private const int LISTED_KINDS = 4;
    // A table by hash keeps at least half of its places free, so a search ends after a step or two.
    private const int FEWEST_PLACES = 16;
    // Spreads the handles of the kinds over the table, whose places they would fill in clusters otherwise.
    private const ulong HASH_FACTOR = 0x9E3779B97F4A7C15;
    // A read takes the values without a lock. An add holds the lock of this slot and puts its value into a free place,
    // or replaces the values by a larger copy where they have no room.
    private readonly ((nint Kind, object Value)[] Values, int Count)[] kept;

    /// <summary>Values of no kind yet.</summary>
    public KeptKindValues() : this([])
    {
    }

    /// <summary>Values that hold the given one from the start; it must be of the kind beside it.</summary>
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

    /// <summary>The value of its kind among the values, or None where they hold none.</summary>
    private static OneOf<TValue, None> KeptValue<TValue>((nint Kind, object Value)[] values)
        where TValue : notnull
    {
        var place = Place(values, typeof(TValue).TypeHandle.Value);
        return place < values.Length
            ? AsKind<TValue>(values[place].Value)
            : new None(typeof(TValue));
    }

    /// <summary>The value of its kind among the values, or the one made from the state where they hold none.</summary>
    private TValue Found<TValue, TState>((nint Kind, object Value)[] values, TState state, Func<TState, TValue> stateAsValue)
        where TValue : notnull
    {
        // A kind is known by its handle in the runtime, which a shared generic method reads faster than its Type.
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

    /// <summary>The kept value as its kind.</summary>
    private static TValue AsKind<TValue>(object value) =>
        // The one place that casts a kept value back: each value is kept under its own kind, so it is of the kind asked.
        // PresetKindValues pairs a given value with its kind.
#pragma warning disable STRICT1021
        (TValue)value;
#pragma warning restore STRICT1021

    /// <summary>The value kept under the kind of the given one, which is that one where the kind had none yet.</summary>
    private object Kept((nint Kind, object Value) value)
    {
        // The value is made outside the lock, so a factory that asks other values waits for no other ask.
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

    /// <summary>The place of the kind among the values, or their length where none of them has it.</summary>
    private static int Place((nint Kind, object Value)[] values, nint kind) =>
        values.Length <= LISTED_KINDS
            ? ListedPlace(values, kind)
            : HashedPlace(values, kind);

    /// <summary>The place of the kind in a list, or its length where no value has the kind.</summary>
    private static int ListedPlace((nint Kind, object Value)[] values, nint kind)
    {
        var place = 0;
        while (place < values.Length && values[place].Kind != kind)
            place++;
        return place;
    }

    /// <summary>The place of the kind in a table by hash, or its length where no value has the kind.</summary>
    private static int HashedPlace((nint Kind, object Value)[] values, nint kind)
    {
        var place = OpenPlace(values, kind);
        // An add writes the kind of a place behind its value, so a read that finds the kind finds the value too.
        return Volatile.Read(ref values[place].Kind) == kind ? place : values.Length;
    }

    /// <summary>The place of the kind in a table by hash, or the free place it would take.</summary>
    private static int OpenPlace((nint Kind, object Value)[] values, nint kind)
    {
        var place = Hash(kind, values.Length);
        // A free place holds the kind 0, which is the handle of no kind.
        while (values[place].Kind != kind && values[place].Kind != 0)
            place = (place + 1) & (values.Length - 1);
        return place;
    }

    /// <summary>The values with one more: a list one longer, or a table by hash for as many as counted.</summary>
    private static (nint Kind, object Value)[] Grown(
        (nint Kind, object Value)[] values,
        (nint Kind, object Value) value,
        int count
    ) =>
        count <= LISTED_KINDS
            ? [.. values, value]
            : Hashed(values, value, count);

    /// <summary>A table by hash of the values and one more, at least half of its places free.</summary>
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

    /// <summary>The first place of the kind in a table of the given length, a power of two.</summary>
    private static int Hash(nint kind, int length) => (int)(((ulong)kind * HASH_FACTOR) >> 40) & (length - 1);
}
