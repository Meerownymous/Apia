using System.Collections.Concurrent;
using System.Collections.Immutable;
using System.Linq.Expressions;
using System.Reflection;
using Apia.Indexes;
using Microsoft.Win32.SafeHandles;
using OneOf;
using Apia.Memory.Store;

namespace Apia.File;

/// <summary>
/// The files of entities: their index and bodies, read together with what a log holds of them. A read of one id
/// costs the same short time however many entities there are, a read of the values of a member costs one read of
/// every entity for each state of the index of ids and a read of each entity found after it, and a directory in the
/// format of an earlier version throws InvalidOperationException.
/// </summary>
public sealed class IndexedEntityFiles<T>(string directory, IEntityJson<T> json)
    : IEntityFiles<T>
{
    // The most bytes of adjoining entities one erasure overwrites.
    private const int MAX_ERASED_BYTES = 1 << 20;

    private readonly Lazy<string> name = new(() => Named(typeof(T)));
    private readonly Lazy<IIdIndex> idIndex = new(() =>
        new SortedIdIndex(
            directory,
            Named(typeof(T))
        )
    );
    private readonly ConcurrentDictionary<MemberInfo, MemberIds> memberIds = new();

    public async Task<OneOf<Versioned<T>, NotFound>> Entity(Guid id, LogState logState) => await
        (
            Logged(logState).Entries
                .TryGetValue(id, out var entry)
                    ? entry.Match<Task<OneOf<Versioned<T>, NotFound>>>(
                        async place =>
                            new Versioned<T>(
                                json.Entity(
                                    await Bytes(place)
                                ),
                                place.Version
                            ),
                        _ =>
                            Task.FromResult<OneOf<Versioned<T>, NotFound>>(
                                new NotFound(id)
                            )
                    )
                    : Indexed(id)
        );

    /// <summary>The entity as the index holds it under this id.</summary>
    private async Task<OneOf<Versioned<T>, NotFound>> Indexed(Guid id)
    {
        var indexState = await idIndex.Value.Places([id]);
        return indexState.Places.TryGetValue(id, out var stored)
            ? new Versioned<T>(
                json.Entity(
                    await Bytes(stored)
                ),
                stored.Version
            )
            : new NotFound(id);
    }

    public async Task<IReadOnlyDictionary<Guid, Guid>> Versions(IReadOnlyCollection<Guid> ids, LogState logState)
    {
        var entries = Logged(logState).Entries;
        var versions = (
            await idIndex.Value.Places(
                ids.Where(id => !entries.ContainsKey(id))
                    .ToList()
            )
        ).Places
            .ToDictionary(place => place.Key, place => place.Value.Version);
        foreach (var id in ids.Where(entries.ContainsKey))
            entries[id].Switch(place => versions[id] = place.Version, _ => { });
        return versions;
    }

    public async Task<IAsyncEnumerable<Versioned<T>>> Entities(LogState logState)
    {
        var entries = Logged(logState);
        var indexState = await idIndex.Value.Entities();
        Directory.CreateDirectory(directory);
        // The marks show that this state is still read, the index's own and the log's, and its bytes stay as they are
        // until the marks are let go. Opened for reading, they are locked on every file system .NET locks at all.
        var marks = new List<IDisposable> { Mark(
            Path.Combine(directory, $"{name.Value}.{Math.Max(entries.Sequence, indexState.Generation)}.reading")
        ) };
        try
        {
            return Streamed(
                indexState.Entities,
                entries,
                marks,
                entries.Entries.Count == 0 ? new None(typeof(SafeFileHandle)) : MarkedLog(logState, marks)
            );
        }
        catch
        {
            marks.ForEach(mark => mark.Dispose());
            throw;
        }
    }

    public async Task<IReadOnlyCollection<Versioned<T>>> Holding(MemberValues asked, LogState logState)
    {
        var entries = Logged(logState);
        var known = await Known(asked.Member, entries);
        var held = new List<KeyValuePair<Guid, Versioned<T>>>();
        // Each file of bodies is opened once for all the places in it.
        foreach (var file in
            (
                await idIndex.Value.Places(
                    asked.Values.SelectMany(value => known.Ids.TryGetValue(value, out var ids) ? ids : [])
                        .Where(id => !entries.Entries.ContainsKey(id))
                        .ToList()
                )
            ).Places
                .GroupBy(place => place.Value.File)
        )
        {
            using var opened = Handle(file.Key);
            foreach (var place in file)
                held.Add(
                    KeyValuePair.Create(
                        place.Key,
                        new Versioned<T>(
                            json.Entity(
                                await Bytes(opened, place.Value)
                            ),
                            place.Value.Version
                        )
                    )
                );
        }
        // What the log saved is read entity by entity, as the index of the member holds none of it.
        foreach (var saved in Saved(entries))
        {
            var entity = json.Entity(
                await Bytes(saved.Value)
            );
            if (known.EntityAsValue(entity) is { } value && asked.Values.Contains(value))
                held.Add(
                    KeyValuePair.Create(
                        saved.Key,
                        new Versioned<T>(entity, saved.Value.Version)
                    )
                );
        }
        return held.OrderBy(entity => entity.Key.ToString("N"), StringComparer.Ordinal)
            .Select(entity => entity.Value)
            .ToList();
    }

    /// <summary>
    /// The ids by value of the member, for the index of ids as it stands, leaving out what the log holds an entry of.
    /// </summary>
    private async Task<MemberIds> Known(MemberInfo member, EntityLog entries)
    {
        var generation = (await idIndex.Value.Places([])).Generation;
        if (!memberIds.TryGetValue(member, out var known) || known.Generation != generation)
            known = memberIds[member] = await Gathered(member, entries);
        return known;
    }

    /// <summary>
    /// The ids by value of the member, of every entity the index of ids names and the log holds no entry of.
    /// </summary>
    // An entry stays in the log until the index of ids takes it in under a new generation, so leaving it out here holds
    // for every read of this generation; the bytes the index names for it may be overwritten already.
    private async Task<MemberIds> Gathered(MemberInfo member, EntityLog entries)
    {
        var entity = Expression.Parameter(typeof(T), "entity");
        var entityAsValue = Expression.Lambda<Func<T, object?>>(
            Expression.Convert(
                Expression.MakeMemberAccess(entity, member),
                typeof(object)
            ),
            entity
        ).Compile();
        var ids = new Dictionary<object, List<Guid>>();
        var bodies = await idIndex.Value.Entities();
        await foreach (var stored in bodies.Entities)
            if (!entries.Entries.ContainsKey(stored.Id))
                Note(
                    ids,
                    entityAsValue(
                        json.Entity(stored.Body)
                    ),
                    stored.Id
                );
        return new MemberIds(bodies.Generation, entityAsValue, ids);
    }

    /// <summary>Notes the id under the value, where there is one.</summary>
    private static void Note(Dictionary<object, List<Guid>> ids, object? value, Guid id)
    {
        if (value is { } present)
        {
            ids.TryAdd(present, []);
            ids[present]
                .Add(id);
        }
    }

    public async Task<IReadOnlyCollection<OneOf<PendingMove, Erasure, Leftover, EntitySave, EntityRemoval>>> Changes(
        IReadOnlyDictionary<Guid, Versioned<T>> saved,
        IReadOnlyCollection<Guid> removed,
        LogState logState
    )
    {
        // Every saved entity is serialised first, so one that cannot be throws before any step is made.
        var removedIds = removed.ToHashSet();
        var bodies = saved
            .Where(entity => !removedIds.Contains(entity.Key))
            .Select(entity =>
                new EntitySave(
                    directory,
                    name.Value,
                    entity.Key,
                    entity.Value.Version,
                    json.Body(entity.Value.Entity)
                )
            ).ToList();
        var entries = Logged(logState);
        var ids = saved.Keys.Where(id => !removedIds.Contains(id))
            .Concat(removedIds)
            .ToList();
        var indexState = await idIndex.Value.Places(
            entries.Entries.Count == 0
                ? ids
                : ids.Where(id => !entries.Entries.ContainsKey(id))
                    .ToList()
        );
        var readers = new Readers(
            directory,
            name.Value,
            Math.Max(entries.Sequence, indexState.Generation)
        );
        var steps = new List<OneOf<PendingMove, Erasure, Leftover, EntitySave, EntityRemoval>>(ids.Count + indexState.Places.Count + 1);
        steps.AddRange(
            bodies.Select<EntitySave, OneOf<PendingMove, Erasure, Leftover, EntitySave, EntityRemoval>>(body => body)
        );
        steps.AddRange(
            removedIds.Select<Guid, OneOf<PendingMove, Erasure, Leftover, EntitySave, EntityRemoval>>(id => new EntityRemoval(directory, name.Value, id))
        );
        // Only ids stored somewhere end bytes: the ones the index found, and the ones the log saved.
        steps.AddRange(
            Erasures(
                indexState.Places.Values.Concat(
                    Logged(ids, entries)
                ),
                readers
            ).Select<Erasure, OneOf<PendingMove, Erasure, Leftover, EntitySave, EntityRemoval>>(erasure => erasure)
        );
        steps.Add(
            new Leftover(
                Path.Combine(directory, $"{name.Value}.{readers.Generation}.reading"),
                readers
            )
        );
        return steps;
    }

    /// <summary>The name an entity has in its file names, generic arguments spelled out.</summary>
    private static string Named(Type entity) =>
        entity.IsGenericType
            ? $"{entity.Name[..entity.Name.IndexOf('`')]}-{string.Join("-", entity.GetGenericArguments().Select(Named))}"
            : entity.Name;

    /// <summary>One erasure for each run of these places lying one behind another.</summary>
    private static IReadOnlyList<Erasure> Erasures(IEnumerable<StoredPlace> places, Readers waitingReaders)
    {
        var erasures = new List<Erasure>();
        foreach (var place in
            places.OrderBy(place => place.File, StringComparer.Ordinal)
                .ThenBy(place => place.Offset)
        )
            if (erasures.Count > 0 && Adjoins(erasures[^1], place))
                erasures[^1] = erasures[^1] with { Length = (int)(place.Offset - erasures[^1].Offset) + place.Length };
            else
                erasures.Add(
                    new Erasure(place.File, place.Offset, place.Length, waitingReaders)
                );
        return erasures;
    }

    /// <summary>
    /// Whether the place starts right behind the newline that ends the erased bytes, and the run reaching over it
    /// stays within what one erasure overwrites.
    /// </summary>
    private static bool Adjoins(Erasure erasure, StoredPlace place) =>
        erasure.File == place.File
            && erasure.Offset + erasure.Length + 1 == place.Offset
            && place.Offset + place.Length - erasure.Offset <= MAX_ERASED_BYTES;

    /// <summary>What the log holds of these entities, nothing where it holds nothing.</summary>
    private EntityLog Logged(LogState logState) =>
        logState.EntityLogs.TryGetValue(
            Path.Combine(directory, name.Value),
            out var entries
        )
            ? entries
            : new EntityLog(directory, name.Value, 0, ImmutableDictionary<Guid, OneOf<StoredPlace, None>>.Empty);

    /// <summary>Where the log holds the bytes of these ids, for the ids it saved.</summary>
    private static IEnumerable<StoredPlace> Logged(IReadOnlyCollection<Guid> ids, EntityLog entries) =>
        entries.Entries.Count == 0
            ? Array.Empty<StoredPlace>()
            : ids.SelectMany(id => entries.Entries.TryGetValue(id, out var entry)
                ? entry.Match(place => new[] { place }, _ => Array.Empty<StoredPlace>())
                : Array.Empty<StoredPlace>()
            );

    /// <summary>The log opened for reading, behind a mark that is added to these.</summary>
    private static SafeFileHandle MarkedLog(LogState logState, ICollection<IDisposable> marks)
    {
        marks.Add(
            Mark($"{logState.Log[..^".log".Length]}.reading")
        );
        return Handle(logState.Log);
    }

    /// <summary>A mark file opened for reading, beside every other reader of its state.</summary>
    private static FileStream Mark(string path) =>
        new(path, FileMode.OpenOrCreate, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);

    /// <summary>A file opened for reading beside writers that append to it.</summary>
    private static SafeFileHandle Handle(string path) =>
        System.IO.File.OpenHandle(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);

    /// <summary>
    /// Every entity of a state in index order: what the index names and the log leaves alone, merged with what the log
    /// saved; the marks and the log are let go of at the end of the stream.
    /// </summary>
    private async IAsyncEnumerable<Versioned<T>> Streamed(
        IAsyncEnumerable<StoredEntity> indexedEntities,
        EntityLog entries,
        IReadOnlyList<IDisposable> marks,
        OneOf<SafeFileHandle, None> log
    )
    {
        try
        {
            var loggedIds = entries.Entries.Keys.ToHashSet();
            var saved = new Queue<KeyValuePair<Guid, StoredPlace>>(
                Saved(entries)
            );
            await foreach (var stored in indexedEntities)
            {
                if (loggedIds.Contains(stored.Id))
                    continue;
                // An entity the log saved under a lower id goes first, so the stream stays in index order.
                while (saved.TryPeek(out var next) && next.Key < stored.Id)
                    yield return await SavedEntity(saved.Dequeue().Value, log);
                yield return new Versioned<T>(
                    json.Entity(stored.Body),
                    stored.Version
                );
            }
            foreach (var place in saved)
                yield return await SavedEntity(place.Value, log);
        }
        finally
        {
            log.Switch(held => held.Dispose(), _ => { });
            foreach (var mark in marks)
                mark.Dispose();
        }
    }

    /// <summary>The places of the entities the log saved, under their ids, in index order.</summary>
    private static IEnumerable<KeyValuePair<Guid, StoredPlace>> Saved(EntityLog entries) =>
        entries.Entries
            .OrderBy(entry => entry.Key.ToString("N"), StringComparer.Ordinal)
            .SelectMany(entry =>
                entry.Value.Match(
                    place => new[] { KeyValuePair.Create(entry.Key, place) },
                    _ => Array.Empty<KeyValuePair<Guid, StoredPlace>>()
                )
            );

    /// <summary>The entity the log saved at a place, read through the held log where there is one.</summary>
    private async Task<Versioned<T>> SavedEntity(StoredPlace place, OneOf<SafeFileHandle, None> log) =>
        new(
            json.Entity(
                await log.Match(held => Bytes(held, place), _ => Bytes(place))
            ),
            place.Version
        );

    /// <summary>The bytes lying at a place.</summary>
    private async Task<byte[]> Bytes(StoredPlace place)
    {
        using var held = Handle(place.File);
        return await Bytes(held, place);
    }

    /// <summary>The bytes lying at a place, read from the file it names, held open.</summary>
    private async Task<byte[]> Bytes(SafeFileHandle held, StoredPlace place)
    {
        var body = new byte[place.Length];
        var readBytes = 0;
        while (readBytes < body.Length)
            readBytes += await Brought(
                held,
                body.AsMemory(readBytes),
                place.Offset + readBytes
            );
        return body;
    }

    /// <summary>How many bytes one read brought; a file that ends before them throws.</summary>
    private async Task<int> Brought(SafeFileHandle file, Memory<byte> into, long offset)
    {
        var readBytes = await RandomAccess.ReadAsync(file, into, offset);
        return readBytes > 0
            ? readBytes
            : throw new EndOfStreamException($"The files of {name.Value} end before the bytes their index or log names.");
    }

    /// <summary>
    /// The ids of the entities by the value their member holds, read by the given function, in a state of the index of
    /// ids.
    /// </summary>
    private sealed record MemberIds(
        long Generation,
        Func<T, object?> EntityAsValue,
        IReadOnlyDictionary<object, List<Guid>> Ids
    );
}
