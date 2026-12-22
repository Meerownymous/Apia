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
/// The files of entities, their index and bodies; a directory in the format of an earlier version throws
/// InvalidOperationException.
/// </summary>
public sealed class IndexedEntityFiles<T> : EntityFilesEnvelope<T>
{
    // The most bytes of adjoining entities one erasure overwrites.
    private const int MAX_ERASED_BYTES = 1 << 20;

    /// <summary>The files of the entities in the given directory.</summary>
    public IndexedEntityFiles(string directory, IEntityJson<T> json)
        : this(
            directory,
            json,
            new Lazy<IIdIndex>(() =>
                new FormatVerifyingIdIndex(
                    directory,
                    EarlierName(typeof(T)),
                    new SortedIdIndex(directory, $"{typeof(T)}")
                )
            ),
            new ConcurrentDictionary<MemberInfo, MemberIds>()
        )
    {
    }

    private IndexedEntityFiles(string directory, IEntityJson<T> json, Lazy<IIdIndex> idIndex, ConcurrentDictionary<MemberInfo, MemberIds> memberIds)
        : base(
            (id, logState) => Entity(directory, json, idIndex, id, logState),
            (ids, logState) => Versions(directory, idIndex, ids, logState),
            logState => Entities(directory, json, idIndex, logState),
            (asked, logState) => Holding(directory, json, idIndex, memberIds, asked, logState),
            (saved, removed, logState) => Changes(directory, json, idIndex, saved, removed, logState)
        )
    {
    }

    private static async Task<OneOf<Versioned<T>, NotFound>> Entity(string directory, IEntityJson<T> json, Lazy<IIdIndex> idIndex, Guid id, LogState logState) => await
        (
            Logged(directory, logState).Entries
                .TryGetValue(id, out var entry)
                    ? Task.FromResult(
                        entry.Match<OneOf<Versioned<T>, NotFound>>(
                            place => StoredEntity(json, place),
                            _ => new NotFound(id)
                        )
                    )
                    : Indexed(json, idIndex, id)
        );

    /// <summary>The entity as the index holds it under this id.</summary>
    private static async Task<OneOf<Versioned<T>, NotFound>> Indexed(IEntityJson<T> json, Lazy<IIdIndex> idIndex, Guid id) =>
        (await idIndex.Value.Places([id])).Places
            .TryGetValue(id, out var stored)
                ? StoredEntity(json, stored)
                : new NotFound(id);

    /// <summary>The entity lying at a place.</summary>
    private static Versioned<T> StoredEntity(IEntityJson<T> json, StoredPlace place)
    {
        using var held = Handle(place.File);
        return StoredEntity(json, held, place);
    }

    /// <summary>The entity lying at a place of the file held open.</summary>
    private static Versioned<T> StoredEntity(IEntityJson<T> json, SafeFileHandle held, StoredPlace place) =>
        new(
            json.Entity(
                Bytes(held, place)
            ),
            place.Version
        );

    private static async Task<IReadOnlyDictionary<Guid, Guid>> Versions(string directory, Lazy<IIdIndex> idIndex, IReadOnlyCollection<Guid> ids, LogState logState)
    {
        var entries = Logged(directory, logState).Entries;
        var indexedIds = ids.Where(id => !entries.ContainsKey(id))
            .ToList();
        var versions = indexedIds.Count == 0
            ? new Dictionary<Guid, Guid>()
            : (await idIndex.Value.Places(indexedIds)).Places
                .ToDictionary(place => place.Key, place => place.Value.Version);
        foreach (var id in ids.Where(entries.ContainsKey))
            entries[id].Switch(place => versions[id] = place.Version, _ => { });
        return versions;
    }

    private static async Task<IAsyncEnumerable<Versioned<T>>> Entities(string directory, IEntityJson<T> json, Lazy<IIdIndex> idIndex, LogState logState)
    {
        var entries = Logged(directory, logState);
        var indexState = await idIndex.Value.Entities();
        return Marked(
            directory,
            entries,
            indexState.Generation,
            logState,
            (marks, log) => Streamed(json, indexState.Entities, entries, marks, log)
        );
    }

    private static async Task<IAsyncEnumerable<Versioned<T>>> Holding(string directory, IEntityJson<T> json, Lazy<IIdIndex> idIndex, ConcurrentDictionary<MemberInfo, MemberIds> memberIds, MemberValues asked, LogState logState)
    {
        var entries = Logged(directory, logState);
        var generation = (await idIndex.Value.Places([])).Generation;
        OneOf<MemberIds, IndexedBodies> index = memberIds.TryGetValue(asked.Member, out var known) && known.Generation == generation
            ? known
            : await idIndex.Value.Entities();
        return Marked(
            directory,
            entries,
            generation,
            logState,
            (marks, log) => Held(json, memberIds, asked, index, entries, marks, log)
        );
    }

    /// <summary>
    /// The stream over a state that marks show as being read; its bytes stay as they are until the marks are let go.
    /// </summary>
    private static IAsyncEnumerable<Versioned<T>> Marked(
        string directory,
        EntityLog entries,
        long generation,
        LogState logState,
        Func<IReadOnlyList<IDisposable>, OneOf<SafeFileHandle, None>, IAsyncEnumerable<Versioned<T>>> entities
    )
    {
        Directory.CreateDirectory(directory);
        // Opened for reading, the marks are locked on every file system .NET locks at all.
        var marks = new List<IDisposable> { Mark(
            Path.Combine(directory, $"{typeof(T)}.{Math.Max(entries.Sequence, generation)}.reading")
        ) };
        try
        {
            return entities(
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

    /// <summary>
    /// The entities whose member holds one of the values asked, ascending by id; the marks and the log are let go at the
    /// end.
    /// </summary>
    private static async IAsyncEnumerable<Versioned<T>> Held(
        IEntityJson<T> json,
        ConcurrentDictionary<MemberInfo, MemberIds> memberIds,
        MemberValues asked,
        OneOf<MemberIds, IndexedBodies> index,
        EntityLog entries,
        IReadOnlyList<IDisposable> marks,
        OneOf<SafeFileHandle, None> log
    )
    {
        try
        {
            var known = await index.Match(
                Task.FromResult,
                bodies => Gathered(json, asked.Member, bodies, entries)
            );
            memberIds.AddOrUpdate(
                asked.Member,
                known,
                (_, present) => present.Generation > known.Generation ? present : known
            );
            var held = Indexed(json, asked, known, entries);
            // What the log saved is read entity by entity, as the index of the member holds none of it.
            foreach (var saved in Saved(entries))
            {
                var entity = SavedEntity(json, saved.Value, log);
                if (known.EntityAsValue(entity.Entity) is { } value && asked.Values.Contains(value))
                    held.Add(
                        KeyValuePair.Create(saved.Key, entity)
                    );
            }
            foreach (var entity in held.OrderBy(entity => entity.Key))
                yield return entity.Value;
        }
        finally
        {
            log.Switch(opened => opened.Dispose(), _ => { });
            foreach (var mark in marks)
                mark.Dispose();
        }
    }

    /// <summary>The entities the index of the member names under the values asked, without the ids the log holds.</summary>
    private static List<KeyValuePair<Guid, Versioned<T>>> Indexed(IEntityJson<T> json, MemberValues asked, MemberIds known, EntityLog entries)
    {
        var held = new List<KeyValuePair<Guid, Versioned<T>>>();
        // Each file of bodies is opened once for all the places in it.
        foreach (var file in
            asked.Values
                .SelectMany(value => known.Places.TryGetValue(value, out var places) ? places : [])
                .Where(place => !entries.Entries.ContainsKey(place.Key))
                .GroupBy(place => place.Value.File)
        )
        {
            using var opened = Handle(file.Key);
            foreach (var place in file)
                held.Add(
                    KeyValuePair.Create(
                        place.Key,
                        StoredEntity(json, opened, place.Value)
                    )
                );
        }
        return held;
    }

    /// <summary>
    /// The places by value of the member, of every entity the bodies name and the log holds no entry of.
    /// </summary>
    // An entry stays in the log until the index of ids takes it in under a new generation, so leaving it out here holds
    // for every read of this generation; the bytes the index names for it may be overwritten already.
    private static async Task<MemberIds> Gathered(IEntityJson<T> json, MemberInfo member, IndexedBodies bodies, EntityLog entries)
    {
        var entity = Expression.Parameter(typeof(T), "entity");
        var entityAsValue = Expression.Lambda<Func<T, object?>>(
            Expression.Convert(
                Expression.MakeMemberAccess(entity, member),
                typeof(object)
            ),
            entity
        ).Compile();
        var places = new Dictionary<object, List<KeyValuePair<Guid, StoredPlace>>>();
        await foreach (var stored in bodies.Entities)
            if (!entries.Entries.ContainsKey(stored.Id))
                Note(
                    places,
                    entityAsValue(
                        json.Entity(stored.Body)
                    ),
                    stored
                );
        return new MemberIds(bodies.Generation, entityAsValue, places);
    }

    /// <summary>Notes the place of the entity under the value, where there is one.</summary>
    private static void Note(Dictionary<object, List<KeyValuePair<Guid, StoredPlace>>> places, object? value, StoredEntity stored)
    {
        if (value is { } present)
        {
            places.TryAdd(present, []);
            places[present]
                .Add(
                    KeyValuePair.Create(stored.Id, stored.Place)
                );
        }
    }

    private static async Task<IReadOnlyCollection<OneOf<PendingMove, Erasure, Leftover, EntitySave, EntityRemoval>>> Changes(
        string directory,
        IEntityJson<T> json,
        Lazy<IIdIndex> idIndex,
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
                    $"{typeof(T)}",
                    entity.Key,
                    entity.Value.Version,
                    json.Body(entity.Value.Entity)
                )
            ).ToList();
        var entries = Logged(directory, logState);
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
            $"{typeof(T)}",
            Math.Max(entries.Sequence, indexState.Generation)
        );
        var steps = new List<OneOf<PendingMove, Erasure, Leftover, EntitySave, EntityRemoval>>(ids.Count + indexState.Places.Count + 1);
        steps.AddRange(
            bodies.Select<EntitySave, OneOf<PendingMove, Erasure, Leftover, EntitySave, EntityRemoval>>(body => body)
        );
        steps.AddRange(
            removedIds.Select<Guid, OneOf<PendingMove, Erasure, Leftover, EntitySave, EntityRemoval>>(
                id =>
                    new EntityRemoval(
                        directory,
                        $"{typeof(T)}",
                        id
                    )
            )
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
                Path.Combine(directory, $"{typeof(T)}.{readers.Generation}.reading"),
                readers
            )
        );
        return steps;
    }

    /// <summary>The name an earlier version gave the files of an entity, generic arguments spelled out.</summary>
    private static string EarlierName(Type entity) =>
        entity.IsGenericType
            ? $"{entity.Name[..entity.Name.IndexOf('`')]}-{string.Join("-", entity.GetGenericArguments().Select(EarlierName))}"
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
    /// Whether the place starts right behind the erased bytes and their run stays within one erasure.
    /// </summary>
    private static bool Adjoins(Erasure erasure, StoredPlace place) =>
        erasure.File == place.File
            && erasure.Offset + erasure.Length + 1 == place.Offset
            && place.Offset + place.Length - erasure.Offset <= MAX_ERASED_BYTES;

    /// <summary>What the log holds of these entities, nothing where it holds nothing.</summary>
    private static EntityLog Logged(string directory, LogState logState) =>
        logState.EntityLogs.TryGetValue(
            Path.Combine(
                directory,
                $"{typeof(T)}"
            ),
            out var entries
        )
            ? entries
            : new EntityLog(
                directory,
                $"{typeof(T)}",
                0,
                ImmutableDictionary<Guid, OneOf<StoredPlace, None>>.Empty
            );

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
    /// Every entity of a state in index order, with the saves of the log; the marks and the log are let go at the
    /// end.
    /// </summary>
    private static async IAsyncEnumerable<Versioned<T>> Streamed(
        IEntityJson<T> json,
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
                    yield return SavedEntity(json, saved.Dequeue().Value, log);
                yield return new Versioned<T>(
                    json.Entity(stored.Body),
                    stored.Place.Version
                );
            }
            foreach (var place in saved)
                yield return SavedEntity(json, place.Value, log);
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
    private static Versioned<T> SavedEntity(IEntityJson<T> json, StoredPlace place, OneOf<SafeFileHandle, None> log) =>
        log.Match(
            held => StoredEntity(json, held, place),
            _ => StoredEntity(json, place)
        );

    /// <summary>The bytes lying at a place, read from the file it names, held open.</summary>
    // A file opened for asynchronous reads brings these few bytes through another thread, which takes longer than the
    // read itself.
    private static byte[] Bytes(SafeFileHandle held, StoredPlace place)
    {
        var body = new byte[place.Length];
        var readBytes = 0;
        while (readBytes < body.Length)
            readBytes += Brought(
                held,
                body.AsSpan(readBytes),
                place.Offset + readBytes
            );
        return body;
    }

    /// <summary>How many bytes one read brought; a file that ends before them throws.</summary>
    private static int Brought(SafeFileHandle file, Span<byte> into, long offset)
    {
        var readBytes = RandomAccess.Read(file, into, offset);
        return readBytes > 0
            ? readBytes
            : throw new EndOfStreamException($"The files of {typeof(T)} end before the bytes their index or log names.");
    }

    /// <summary>The places of the entities by the value their member holds, in one state of the index of ids.</summary>
    private sealed record MemberIds(
        long Generation,
        Func<T, object?> EntityAsValue,
        IReadOnlyDictionary<object, List<KeyValuePair<Guid, StoredPlace>>> Places
    );
}
