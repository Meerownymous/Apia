using System.Collections.Concurrent;
using System.Collections.Immutable;
using System.Linq.Expressions;
using System.Reflection;
using Apia.Indexes;
using Microsoft.Win32.SafeHandles;
using OneOf;
using Apia.Memory.Store;

namespace Apia.File;

/// <summary>Files of one kind of entity, with an index.</summary>
// Throws InvalidOperationException for a directory in the format of an earlier version.
public sealed class IndexedEntityFiles<T> : EntityFilesEnvelope<T>
{
    // One erasure overwrites at most this many bytes of neighbouring entities.
    private const int MAX_ERASED_BYTES = 1 << 20;

    public IndexedEntityFiles(string directory, IEntityJson<T> json)
        : this(
            directory,
            json,
            new Lazy<IIdIndex>(() =>
                new FormatVerifyingIdIndex(
                    directory,
                    EarlierFileName(typeof(T)),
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
            LogOfEntity(directory, logState).Entries
                .TryGetValue(id, out var entry)
                    ? Task.FromResult(
                        entry.Match<OneOf<Versioned<T>, NotFound>>(
                            place => StoredEntity(json, place),
                            _ => new NotFound(id)
                        )
                    )
                    : EntityOrNotFound(json, idIndex, id)
        );

    private static async Task<OneOf<Versioned<T>, NotFound>> EntityOrNotFound(IEntityJson<T> json, Lazy<IIdIndex> idIndex, Guid id) =>
        (await idIndex.Value.Places([id])).Places
            .TryGetValue(id, out var stored)
                ? StoredEntity(json, stored)
                : new NotFound(id);

    private static Versioned<T> StoredEntity(IEntityJson<T> json, StoredPlace place)
    {
        using var held = FileOpenToAppenders(place.File);
        return StoredEntity(json, held, place);
    }

    private static Versioned<T> StoredEntity(IEntityJson<T> json, SafeFileHandle held, StoredPlace place) =>
        new(
            json.Entity(
                BytesOrThrow(held, place)
            ),
            place.Version
        );

    private static async Task<IReadOnlyDictionary<Guid, Guid>> Versions(string directory, Lazy<IIdIndex> idIndex, IReadOnlyCollection<Guid> ids, LogState logState)
    {
        var entries = LogOfEntity(directory, logState).Entries;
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
        var entries = LogOfEntity(directory, logState);
        var indexState = await idIndex.Value.Entities();
        return ProtectedByMarks(
            directory,
            entries,
            indexState.Generation,
            logState,
            (marks, log) => AllEntitiesOfState(json, indexState.Entities, entries, marks, log)
        );
    }

    private static async Task<IAsyncEnumerable<Versioned<T>>> Holding(string directory, IEntityJson<T> json, Lazy<IIdIndex> idIndex, ConcurrentDictionary<MemberInfo, MemberIds> memberIds, MemberValues asked, LogState logState)
    {
        var entries = LogOfEntity(directory, logState);
        var generation = (await idIndex.Value.Places([])).Generation;
        OneOf<MemberIds, IndexedBodies> index = memberIds.TryGetValue(asked.Member, out var known) && known.Generation == generation
            ? known
            : await idIndex.Value.Entities();
        return ProtectedByMarks(
            directory,
            entries,
            generation,
            logState,
            (marks, log) => EntitiesHoldingValues(json, memberIds, asked, index, entries, marks, log)
        );
    }

    private static IAsyncEnumerable<Versioned<T>> ProtectedByMarks(
        string directory,
        EntityLog entries,
        long generation,
        LogState logState,
        Func<IReadOnlyList<IDisposable>, OneOf<SafeFileHandle, None>, IAsyncEnumerable<Versioned<T>>> entities
    )
    {
        // The bytes of the state are not overwritten until the marks are released.
        Directory.CreateDirectory(directory);
        // A mark file opened for reading is locked on every file system where .NET can lock files.
        var marks = new List<IDisposable> { SharedMarkFile(
            Path.Combine(directory, $"{typeof(T)}.{Math.Max(entries.Sequence, generation)}.reading")
        ) };
        try
        {
            return entities(
                marks,
                entries.Entries.Count == 0 ? new None(typeof(SafeFileHandle)) : OpenMarkedLog(logState, marks)
            );
        }
        catch
        {
            marks.ForEach(mark => mark.Dispose());
            throw;
        }
    }

    private static async IAsyncEnumerable<Versioned<T>> EntitiesHoldingValues(
        IEntityJson<T> json,
        ConcurrentDictionary<MemberInfo, MemberIds> memberIds,
        MemberValues asked,
        OneOf<MemberIds, IndexedBodies> index,
        EntityLog entries,
        IReadOnlyList<IDisposable> marks,
        OneOf<SafeFileHandle, None> log
    )
    {
        // The end of the stream releases the marks and the log.
        try
        {
            var known = await index.Match(
                Task.FromResult,
                bodies => PlacesByMemberValue(json, asked.Member, bodies, entries)
            );
            memberIds.AddOrUpdate(
                asked.Member,
                known,
                (_, present) => present.Generation > known.Generation ? present : known
            );
            var held = UnloggedIndexedEntities(json, asked, known, entries);
            // Saves in the log are read one by one, for the index of the member does not have them.
            foreach (var saved in PlacesOfSavedEntities(entries))
            {
                var entity = EntityAtPlace(json, saved.Value, log);
                if (known.EntityAsValues(entity.Entity)
                    .Any(asked.Values.Contains)
                )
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

    private static List<KeyValuePair<Guid, Versioned<T>>> UnloggedIndexedEntities(IEntityJson<T> json, MemberValues asked, MemberIds known, EntityLog entries)
    {
        var held = new List<KeyValuePair<Guid, Versioned<T>>>();
        // Each file is opened once for all its places.
        foreach (var file in
            asked.Values
                .SelectMany(value => known.Places.TryGetValue(value, out var places) ? places : [])
                .Where(place => !entries.Entries.ContainsKey(place.Key))
                .GroupBy(place => place.Value.File)
        )
        {
            using var opened = FileOpenToAppenders(file.Key);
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

    private static async Task<MemberIds> PlacesByMemberValue(IEntityJson<T> json, MemberInfo member, IndexedBodies bodies, EntityLog entries)
    {
        var entity = Expression.Parameter(typeof(T), "entity");
        var read = Expression.Lambda<Func<T, object?>>(
            Expression.Convert(
                Expression.MakeMemberAccess(entity, member),
                typeof(object)
            ),
            entity
        ).Compile();
        Func<T, object[]> entityAsValues = held => read(held) is { } value ? [value] : [];
        var places = new Dictionary<object, List<KeyValuePair<Guid, StoredPlace>>>();
        await foreach (var stored in bodies.Entities)
            // An entry stays in the log until a merge puts it into the index under a new generation. So it can be left
            // out for every read of this generation. Its old bytes may already be overwritten.
            if (!entries.Entries.ContainsKey(stored.Id))
                NotePlaceUnderValues(
                    places,
                    entityAsValues(
                        json.Entity(stored.Body)
                    ),
                    stored
                );
        return new MemberIds(bodies.Generation, entityAsValues, places);
    }

    private static void NotePlaceUnderValues(Dictionary<object, List<KeyValuePair<Guid, StoredPlace>>> places, object[] values, StoredEntity stored)
    {
        foreach (var value in values)
        {
            places.TryAdd(value, []);
            places[value]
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
        // Every entity is written as JSON first, so one that cannot be throws before any step is made.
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
        var entries = LogOfEntity(directory, logState);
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
        // Only ids that are stored already have bytes to erase: those in the index and those saved in the log.
        steps.AddRange(
            ErasuresOfNeighbours(
                indexState.Places.Values.Concat(
                    LoggedPlaces(ids, entries)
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

    private static string EarlierFileName(Type entity) =>
        entity.IsGenericType
            ? $"{entity.Name.Split('`')[0]}-{string.Join("-", entity.GetGenericArguments().Select(EarlierFileName))}"
            : entity.Name;

    private static IReadOnlyList<Erasure> ErasuresOfNeighbours(IEnumerable<StoredPlace> places, Readers waitingReaders)
    {
        var erasures = new List<Erasure>();
        foreach (var place in
            places.OrderBy(place => place.File, StringComparer.Ordinal)
                .ThenBy(place => place.Offset)
        )
            if (erasures.Count > 0 && FitsBehindErasure(erasures[^1], place))
                erasures[^1] = erasures[^1] with { Length = (int)(place.Offset - erasures[^1].Offset) + place.Length };
            else
                erasures.Add(new Erasure(place.File, place.Offset, place.Length, waitingReaders));
        return erasures;
    }

    private static bool FitsBehindErasure(Erasure erasure, StoredPlace place) =>
        erasure.File == place.File
            && erasure.Offset + erasure.Length + 1 == place.Offset
            && place.Offset + place.Length - erasure.Offset <= MAX_ERASED_BYTES;

    private static EntityLog LogOfEntity(string directory, LogState logState) =>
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

    private static IEnumerable<StoredPlace> LoggedPlaces(IReadOnlyCollection<Guid> ids, EntityLog entries) =>
        entries.Entries.Count == 0
            ? Array.Empty<StoredPlace>()
            : ids.SelectMany(id => entries.Entries.TryGetValue(id, out var entry)
                ? entry.Match(place => new[] { place }, _ => Array.Empty<StoredPlace>())
                : Array.Empty<StoredPlace>()
            );

    private static SafeFileHandle OpenMarkedLog(LogState logState, ICollection<IDisposable> marks)
    {
        marks.Add(
            SharedMarkFile($"{logState.Log[..^".log".Length]}.reading")
        );
        return FileOpenToAppenders(logState.Log);
    }

    private static FileStream SharedMarkFile(string path) =>
        new(path, FileMode.OpenOrCreate, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);

    private static SafeFileHandle FileOpenToAppenders(string path) =>
        System.IO.File.OpenHandle(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);

    private static async IAsyncEnumerable<Versioned<T>> AllEntitiesOfState(
        IEntityJson<T> json,
        IAsyncEnumerable<StoredEntity> indexedEntities,
        EntityLog entries,
        IReadOnlyList<IDisposable> marks,
        OneOf<SafeFileHandle, None> log
    )
    {
        // The end of the stream releases the marks and the log.
        try
        {
            var loggedIds = entries.Entries.Keys.ToHashSet();
            var saved = new Queue<KeyValuePair<Guid, StoredPlace>>(
                PlacesOfSavedEntities(entries)
            );
            await foreach (var stored in indexedEntities)
            {
                if (loggedIds.Contains(stored.Id))
                    continue;
                // An entity in the log with a lower id goes first, so the stream stays in the order of the ids.
                while (saved.TryPeek(out var next) && next.Key < stored.Id)
                    yield return EntityAtPlace(json, saved.Dequeue().Value, log);
                yield return new Versioned<T>(
                    json.Entity(stored.Body),
                    stored.Place.Version
                );
            }
            foreach (var place in saved)
                yield return EntityAtPlace(json, place.Value, log);
        }
        finally
        {
            log.Switch(held => held.Dispose(), _ => { });
            foreach (var mark in marks)
                mark.Dispose();
        }
    }

    private static IEnumerable<KeyValuePair<Guid, StoredPlace>> PlacesOfSavedEntities(EntityLog entries) =>
        entries.Entries
            .OrderBy(entry => entry.Key.ToString("N"), StringComparer.Ordinal)
            .SelectMany(entry =>
                entry.Value.Match(
                    place => new[] { KeyValuePair.Create(entry.Key, place) },
                    _ => Array.Empty<KeyValuePair<Guid, StoredPlace>>()
                )
            );

    private static Versioned<T> EntityAtPlace(IEntityJson<T> json, StoredPlace place, OneOf<SafeFileHandle, None> log) =>
        log.Match(
            held => StoredEntity(json, held, place),
            _ => StoredEntity(json, place)
        );

    private static byte[] BytesOrThrow(SafeFileHandle held, StoredPlace place)
    {
        // Read on this thread, for handing a few bytes to another one takes longer.
        var body = new byte[place.Length];
        var readBytes = 0;
        while (readBytes < body.Length)
            readBytes += ReadLengthOrThrow(
                held,
                body.AsSpan(readBytes),
                place.Offset + readBytes
            );
        return body;
    }

    private static int ReadLengthOrThrow(SafeFileHandle file, Span<byte> into, long offset)
    {
        var readBytes = RandomAccess.Read(file, into, offset);
        return readBytes > 0
            ? readBytes
            : throw new EndOfStreamException(
                $"The files of {typeof(T)} end before the bytes their index or log names."
            );
    }

    /// <summary>Places of the entities by the value of their member, for one generation of the index.</summary>
    // An entity whose member is missing has no values.
    private sealed record MemberIds(
        long Generation,
        Func<T, object[]> EntityAsValues,
        IReadOnlyDictionary<object, List<KeyValuePair<Guid, StoredPlace>>> Places
    );
}
