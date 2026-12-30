using OneOf;

namespace Apia.Sources;

/// <summary>Source that creates each object once and keeps it.</summary>
// Two calls at the same time may each create an object. Only one is kept, and both calls get it.
public sealed class StickyObjectSource : IObjectSource
{
    private const int LISTED_OBJECTS = 4;
    private const int FEWEST_PLACES = 16;
    private const ulong HASH_FACTOR = 0x9E3779B97F4A7C15;
    private readonly ((nint Handle, object Object)[] Entries, int Count)[] kept;

    /// <summary>Source without any objects yet.</summary>
    public StickyObjectSource() : this([])
    {
    }

    /// <summary>Source that starts with one object, for its class.</summary>
    // The handle must belong to the type of the object.
    public StickyObjectSource((nint Handle, object Object) given) : this([given])
    {
    }

    private StickyObjectSource((nint Handle, object Object)[] given)
    {
        kept = [(given, given.Length)];
    }

    public TObject Object<TObject, TState>(TState state, Func<TState, TObject> stateAsObject)
        where TObject : notnull =>
        GetOrCreate(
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

    private TObject GetOrCreate<TObject, TState>((nint Handle, object Object)[] entries, TState state, Func<TState, TObject> stateAsObject)
        where TObject : notnull
    {
        var handle = typeof(TObject).TypeHandle.Value;
        var place = PlaceOrEnd(entries, handle);
        return AsTyped<TObject>(
            place < entries.Length
                ? entries[place].Object
                : GetOrAdd(
                    (handle, stateAsObject(state))
                )
        );
    }

    private static TObject AsTyped<TObject>(object kept) =>
#pragma warning disable SNIP1021_Cast
        (TObject)kept;
#pragma warning restore SNIP1021_Cast

    private object GetOrAdd((nint Handle, object Object) entry)
    {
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
        return HoldsFinishedEntry(entries, place, handle) ? place : entries.Length;
    }

    private static bool HoldsFinishedEntry((nint Handle, object Object)[] entries, int place, nint handle) =>
        Volatile.Read(ref entries[place].Handle) == handle;

    private static int TakenOrFreePlace((nint Handle, object Object)[] entries, nint handle)
    {
        var place = HashSlot(handle, entries.Length);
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

    private static int HashSlot(nint handle, int length) =>
        (int)(((ulong)handle * HASH_FACTOR) >> 40) & (length - 1);
}
