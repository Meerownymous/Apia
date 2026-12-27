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
        Found(
            Volatile.Read(ref kept[0].Entries),
            state,
            stateAsObject
        );

    public OneOf<TObject, None> Object<TObject>()
        where TObject : notnull =>
        Object<TObject>(
            Volatile.Read(ref kept[0].Entries)
        );

    /// <summary>Object of the class, or None.</summary>
    private static OneOf<TObject, None> Object<TObject>((nint Handle, object Object)[] entries)
        where TObject : notnull
    {
        var place = Place(entries, typeof(TObject).TypeHandle.Value);
        return place < entries.Length
            ? AsTyped<TObject>(entries[place].Object)
            : new None(typeof(TObject));
    }

    /// <summary>Object of the class, or a new one made from the state.</summary>
    private TObject Found<TObject, TState>((nint Handle, object Object)[] entries, TState state, Func<TState, TObject> stateAsObject)
        where TObject : notnull
    {
        // The runtime's handle identifies a type, and a shared generic method reads it faster than the Type.
        var handle = typeof(TObject).TypeHandle.Value;
        var place = Place(entries, handle);
        return AsTyped<TObject>(
            place < entries.Length
                ? entries[place].Object
                : Kept(
                    (handle, stateAsObject(state))
                )
        );
    }

    /// <summary>Kept object, cast to its class.</summary>
    private static TObject AsTyped<TObject>(object kept) =>
        // This is the only place that casts a kept object back. Each object is kept under its own type, so the cast is
        // safe. PresetObjectSource pairs a given object with its type.
#pragma warning disable STRICT1021
        (TObject)kept;
#pragma warning restore STRICT1021

    /// <summary>Object kept for the class: this one, or one another call kept first.</summary>
    private object Kept((nint Handle, object Object) entry)
    {
        // The object is made outside the lock, so a factory that asks for other objects blocks no other call.
        lock (kept)
        {
            var entries = kept[0].Entries;
            var place = Place(entries, entry.Handle);
            if (place == entries.Length)
            {
                kept[0].Count++;
                if (entries.Length > LISTED_OBJECTS && 2 * kept[0].Count <= entries.Length)
                    Put(entries, entry);
                else
                    Volatile.Write(
                        ref kept[0].Entries,
                        Grown(entries, entry, kept[0].Count)
                    );
            }
            return place < entries.Length ? entries[place].Object : entry.Object;
        }
    }

    /// <summary>Place of the handle, or the number of places if absent.</summary>
    private static int Place((nint Handle, object Object)[] entries, nint handle) =>
        entries.Length <= LISTED_OBJECTS
            ? ListedPlace(entries, handle)
            : HashedPlace(entries, handle);

    /// <summary>Place of the handle in a list, or its length if absent.</summary>
    private static int ListedPlace((nint Handle, object Object)[] entries, nint handle)
    {
        var place = 0;
        while (place < entries.Length && entries[place].Handle != handle)
            place++;
        return place;
    }

    /// <summary>Place of the handle in a hash table, or its length if absent.</summary>
    private static int HashedPlace((nint Handle, object Object)[] entries, nint handle)
    {
        var place = OpenPlace(entries, handle);
        // An add writes the object before the handle, so a read that finds the handle also finds its object.
        return Volatile.Read(ref entries[place].Handle) == handle ? place : entries.Length;
    }

    /// <summary>Place of the handle in a hash table, or the free place it would take.</summary>
    private static int OpenPlace((nint Handle, object Object)[] entries, nint handle)
    {
        var place = Hash(handle, entries.Length);
        // The handle 0 marks a free place, for no type has it.
        while (entries[place].Handle != handle && entries[place].Handle != 0)
            place = (place + 1) & (entries.Length - 1);
        return place;
    }

    /// <summary>Entries and one more, as a list or, once there are many, a hash table.</summary>
    private static (nint Handle, object Object)[] Grown(
        (nint Handle, object Object)[] entries,
        (nint Handle, object Object) entry,
        int count
    ) =>
        count <= LISTED_OBJECTS
            ? [.. entries, entry]
            : Hashed(entries, entry, count);

    /// <summary>Hash table of the entries and one more, at least half free.</summary>
    private static (nint Handle, object Object)[] Hashed(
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
                Put(table, known);
        Put(table, entry);
        return table;
    }

    /// <summary>Puts the entry into its free place.</summary>
    private static void Put((nint Handle, object Object)[] table, (nint Handle, object Object) entry)
    {
        var place = OpenPlace(table, entry.Handle);
        table[place].Object = entry.Object;
        Volatile.Write(ref table[place].Handle, entry.Handle);
    }

    /// <summary>First place to look for the handle in a hash table, its length a power of two.</summary>
    private static int Hash(nint handle, int length) => (int)(((ulong)handle * HASH_FACTOR) >> 40) & (length - 1);
}
