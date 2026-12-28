using OneOf;

namespace Apia.Sources;

/// <summary>Source that makes each object once and keeps it.</summary>
// Two calls at once may each make an object. One is kept, and both calls get it.
public sealed class StickyObjectSource : IObjectSource
{
    // Up to four types, a search through a list is as fast as one in a hash table, and a list has no unused places.
    private const int LISTED_OBJECTS = 4;
    // A hash table keeps at least half of its places free, so a search ends after a step or two.
    private const int FEWEST_PLACES = 16;
    // Spreads the handles over the table, for without it they would fill neighbouring places.
    private const ulong HASH_FACTOR = 0x9E3779B97F4A7C15;
    // A read takes no lock. An add locks this array and puts its object into a free place, or replaces the entries by a
    // larger copy when they are full.
    private readonly ((nint Handle, object Object)[] Entries, int Count)[] kept;

    /// <summary>No objects yet.</summary>
    public StickyObjectSource() : this([])
    {
    }

    /// <summary>One object from the start, for its class.</summary>
    // The handle must be the one of the type of the object.
    public StickyObjectSource((nint Handle, object Object) given) : this([given])
    {
    }

    private StickyObjectSource((nint Handle, object Object)[] given)
    {
        kept = [(given, given.Length)];
    }

    public TObject Object<TObject, TState>(TState state, Func<TState, TObject> stateAsObject)
        where TObject : notnull =>
        KeptOrNew(
            Volatile.Read(ref kept[0].Entries),
            state,
            stateAsObject
        );

    public OneOf<TObject, None> Object<TObject>()
        where TObject : notnull =>
        KeptOrNone<TObject>(
            Volatile.Read(ref kept[0].Entries)
        );

    private static OneOf<TObject, None> KeptOrNone<TObject>((nint Handle, object Object)[] entries)
        where TObject : notnull
    {
        var place = PlaceOrEnd(entries, typeof(TObject).TypeHandle.Value);
        return place < entries.Length
            ? AsTyped<TObject>(entries[place].Object)
            : new None(typeof(TObject));
    }

    private TObject KeptOrNew<TObject, TState>((nint Handle, object Object)[] entries, TState state, Func<TState, TObject> stateAsObject)
        where TObject : notnull
    {
        // The runtime's handle identifies a type, and a shared generic method reads it faster than the Type.
        var handle = typeof(TObject).TypeHandle.Value;
        var place = PlaceOrEnd(entries, handle);
        return AsTyped<TObject>(
            place < entries.Length
                ? entries[place].Object
                : FirstKept(
                    (handle, stateAsObject(state))
                )
        );
    }

    private static TObject AsTyped<TObject>(object kept) =>
        // This is the only place that casts a kept object back. Each object is kept under its own type, so the cast is
        // safe. PresetObjectSource pairs a given object with its type.
#pragma warning disable STRICT1021
        (TObject)kept;
#pragma warning restore STRICT1021

    private object FirstKept((nint Handle, object Object) entry)
    {
        // The object is made outside the lock, so a factory that asks for other objects blocks no other call.
        lock (kept)
        {
            var entries = kept[0].Entries;
            var place = PlaceOrEnd(entries, entry.Handle);
            if (place == entries.Length)
            {
                kept[0].Count++;
                if (entries.Length > LISTED_OBJECTS && 2 * kept[0].Count <= entries.Length)
                    PutInFreePlace(entries, entry);
                else
                    Volatile.Write(
                        ref kept[0].Entries,
                        GrownByEntry(entries, entry, kept[0].Count)
                    );
            }
            return place < entries.Length ? entries[place].Object : entry.Object;
        }
    }

    private static int PlaceOrEnd((nint Handle, object Object)[] entries, nint handle) =>
        entries.Length <= LISTED_OBJECTS
            ? ListedPlaceOrEnd(entries, handle)
            : HashedPlaceOrEnd(entries, handle);

    private static int ListedPlaceOrEnd((nint Handle, object Object)[] entries, nint handle)
    {
        var place = 0;
        while (place < entries.Length && entries[place].Handle != handle)
            place++;
        return place;
    }

    private static int HashedPlaceOrEnd((nint Handle, object Object)[] entries, nint handle)
    {
        var place = TakenOrFreePlace(entries, handle);
        // An add writes the object before the handle, so a read that finds the handle also finds its object.
        return Volatile.Read(ref entries[place].Handle) == handle ? place : entries.Length;
    }

    private static int TakenOrFreePlace((nint Handle, object Object)[] entries, nint handle)
    {
        var place = FirstPlaceToSearch(handle, entries.Length);
        // The handle 0 marks a free place, for no type has it.
        while (entries[place].Handle != handle && entries[place].Handle != 0)
            place = (place + 1) & (entries.Length - 1);
        return place;
    }

    private static (nint Handle, object Object)[] GrownByEntry(
        (nint Handle, object Object)[] entries,
        (nint Handle, object Object) entry,
        int count
    ) =>
        count <= LISTED_OBJECTS
            ? [.. entries, entry]
            : HashedWithEntry(entries, entry, count);

    private static (nint Handle, object Object)[] HashedWithEntry(
        (nint Handle, object Object)[] entries,
        (nint Handle, object Object) entry,
        int count
    )
    {
        var length = FEWEST_PLACES;
        while (length < 2 * count)
            length *= 2;
        var table = new (nint Handle, object Object)[length];
        foreach (var known in entries)
            if (known.Handle != 0)
                PutInFreePlace(table, known);
        PutInFreePlace(table, entry);
        return table;
    }

    private static void PutInFreePlace((nint Handle, object Object)[] table, (nint Handle, object Object) entry)
    {
        var place = TakenOrFreePlace(table, entry.Handle);
        table[place].Object = entry.Object;
        Volatile.Write(ref table[place].Handle, entry.Handle);
    }

    private static int FirstPlaceToSearch(nint handle, int length) =>
        // The length is a power of two.
        (int)(((ulong)handle * HASH_FACTOR) >> 40) & (length - 1);
}
