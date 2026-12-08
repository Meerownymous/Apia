using System.Collections.Immutable;
using Microsoft.Win32.SafeHandles;
using OneOf;
using Apia.Memory.Store;

namespace Apia.File;

/// <summary>
/// An entity type's files: its index and bodies, and what the directory's commit log holds for it in front of
/// them. A read of one id costs the same short time however many entities the type holds, a commit appends
/// what it changed to the log, and a directory in the format of an earlier version throws
/// InvalidOperationException.
/// </summary>
public sealed class IndexedEntityFile<T>(string directory, IEntityJson<T> json)
    : IEntityFile<T>
{
    // The most bytes of adjoining entities one erasure overwrites.
    private const int LongestRun = 1 << 20;

    private readonly Lazy<string> type = new(() => Named(typeof(T)));
    private readonly Lazy<IEntityIndex> index = new(() =>
        new SortedEntityIndex(
            directory,
            Named(typeof(T))
        )
    );

    public async Task<OneOf<Versioned<T>, NotFound>> Entity(Guid id, LogState logged) => await
        (
            Logged(logged).Entries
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
        var found = await index.Value.Places([id]);
        return found.Places.TryGetValue(id, out var stored)
            ? new Versioned<T>(
                json.Entity(
                    await Bytes(stored)
                ),
                stored.Version
            )
            : new NotFound(id);
    }

    public async Task<IReadOnlyDictionary<Guid, Guid>> Versions(IReadOnlyCollection<Guid> ids, LogState logged)
    {
        var entries = Logged(logged).Entries;
        var versions = (
            await index.Value.Places(
                ids.Where(id => !entries.ContainsKey(id))
                    .ToList()
            )
        ).Places
            .ToDictionary(place => place.Key, place => place.Value.Version);
        foreach (var id in ids.Where(entries.ContainsKey))
            entries[id].Switch(place => versions[id] = place.Version, _ => { });
        return versions;
    }

    public async Task<IAsyncEnumerable<Versioned<T>>> Entities(LogState logged)
    {
        var entries = Logged(logged);
        var based = await index.Value.Entities();
        Directory.CreateDirectory(directory);
        // The marks tell a publication that this state is still read, the type's own and the log's; its bytes
        // stay as they are until the marks are let go. Opened for reading, they are locked on every file system
        // .NET locks at all.
        var marks = new List<IDisposable> { Mark(
            Path.Combine(directory, $"{type.Value}.{Math.Max(entries.Generation, based.Generation)}.reading")
        ) };
        try
        {
            return Streamed(
                based.Entities,
                entries,
                marks,
                entries.Entries.Count == 0 ? new None(typeof(SafeFileHandle)) : MarkedLog(logged, marks)
            );
        }
        catch
        {
            marks.ForEach(mark => mark.Dispose());
            throw;
        }
    }

    public async Task<IReadOnlyCollection<OneOf<PendingMove, Erasure, Leftover, SavedEntity, RemovedEntity>>> Changes(
        IReadOnlyDictionary<Guid, Versioned<T>> saved,
        IReadOnlyCollection<Guid> removed,
        LogState logged
    )
    {
        // Every saved entity is serialised before anything is staged, so one that cannot be leaves the commit
        // with nothing to publish.
        var removing = removed.ToHashSet();
        var bodies = saved
            .Where(entity => !removing.Contains(entity.Key))
            .Select(entity =>
                new SavedEntity(
                    directory,
                    type.Value,
                    entity.Key,
                    entity.Value.Version,
                    json.Body(entity.Value.Entity)
                )
            )
            .ToList();
        var entries = Logged(logged);
        var ids = saved.Keys.Where(id => !removing.Contains(id))
            .Concat(removing)
            .ToList();
        var based = await index.Value.Places(
            entries.Entries.Count == 0
                ? ids
                : ids.Where(id => !entries.Entries.ContainsKey(id))
                    .ToList()
        );
        var readers = new Readers(
            directory,
            type.Value,
            Math.Max(entries.Generation, based.Generation)
        );
        var steps = new List<OneOf<PendingMove, Erasure, Leftover, SavedEntity, RemovedEntity>>(ids.Count + based.Places.Count + 1);
        steps.AddRange(
            bodies.Select<SavedEntity, OneOf<PendingMove, Erasure, Leftover, SavedEntity, RemovedEntity>>(body => body)
        );
        steps.AddRange(
            removing.Select<Guid, OneOf<PendingMove, Erasure, Leftover, SavedEntity, RemovedEntity>>(id => new RemovedEntity(directory, type.Value, id))
        );
        // Only ids stored somewhere end bytes: the ones the index found, and the ones the log saved.
        steps.AddRange(
            Erasures(
                based.Places.Values.Concat(
                    Logged(ids, entries)
                ),
                readers
            )
                .Select<Erasure, OneOf<PendingMove, Erasure, Leftover, SavedEntity, RemovedEntity>>(erasure => erasure)
        );
        steps.Add(
            new Leftover(
                Path.Combine(directory, $"{type.Value}.{readers.Generation}.reading"),
                readers
            )
        );
        return steps;
    }

    /// <summary>The type's name as its files carry it, a generic type's arguments spelled out so that two of its kinds keep files apart.</summary>
    private static string Named(Type type) =>
        type.IsGenericType
            ? $"{type.Name[..type.Name.IndexOf('`')]}-{string.Join("-", type.GetGenericArguments().Select(Named))}"
            : type.Name;

    /// <summary>
    /// An erasure over each run of these places lying one behind another, so that entities ended together are
    /// recorded and overwritten as one.
    /// </summary>
    private static IReadOnlyList<Erasure> Erasures(IEnumerable<StoredPlace> places, Readers waiting)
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
                    new Erasure(place.File, place.Offset, place.Length, waiting)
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
            && place.Offset + place.Length - erasure.Offset <= LongestRun;

    /// <summary>What the log holds for this type, nothing where it holds nothing.</summary>
    private TypeLog Logged(LogState logged) =>
        logged.Types.TryGetValue(
            Path.Combine(directory, type.Value),
            out var entries
        )
            ? entries
            : new TypeLog(directory, type.Value, 0, ImmutableDictionary<Guid, OneOf<StoredPlace, None>>.Empty);

    /// <summary>Where the log holds the bytes of these ids, for the ids it saved.</summary>
    private static IEnumerable<StoredPlace> Logged(IReadOnlyCollection<Guid> ids, TypeLog entries) =>
        entries.Entries.Count == 0
            ? Array.Empty<StoredPlace>()
            : ids.SelectMany(id => entries.Entries.TryGetValue(id, out var entry)
                ? entry.Match(place => new[] { place }, _ => Array.Empty<StoredPlace>())
                : Array.Empty<StoredPlace>()
            );

    /// <summary>The log opened for reading, behind a mark that is added to these.</summary>
    private static SafeFileHandle MarkedLog(LogState logged, ICollection<IDisposable> marks)
    {
        marks.Add(
            Mark($"{logged.Log[..^".log".Length]}.reading")
        );
        return Handle(logged.Log);
    }

    /// <summary>A mark file opened for reading, beside every other reader of its state.</summary>
    private static FileStream Mark(string path) =>
        new(path, FileMode.OpenOrCreate, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);

    /// <summary>A file opened for reading beside the commits that append to it.</summary>
    private static SafeFileHandle Handle(string path) =>
        System.IO.File.OpenHandle(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);

    /// <summary>
    /// Every entity of a state: what the index names and the log leaves alone, then what the log saved, in
    /// index order; the marks and the log are let go of at the end of the stream.
    /// </summary>
    private async IAsyncEnumerable<Versioned<T>> Streamed(
        IAsyncEnumerable<StoredEntity> based,
        TypeLog entries,
        IReadOnlyList<IDisposable> marks,
        OneOf<SafeFileHandle, None> log
    )
    {
        try
        {
            var logged = entries.Entries.Keys.ToHashSet();
            await foreach (var stored in based)
                if (!logged.Contains(stored.Id))
                    yield return new Versioned<T>(
                        json.Entity(stored.Body),
                        stored.Version
                    );
            foreach (var place in Saved(entries))
                yield return new Versioned<T>(
                    json.Entity(
                        await log.Match(held => Bytes(held, place), _ => Bytes(place))
                    ),
                    place.Version
                );
        }
        finally
        {
            log.Switch(held => held.Dispose(), _ => { });
            foreach (var mark in marks)
                mark.Dispose();
        }
    }

    /// <summary>The places of the entities the log saved for this type, in index order.</summary>
    private static IEnumerable<StoredPlace> Saved(TypeLog entries) =>
        entries.Entries
            .OrderBy(entry => entry.Key.ToString("N"), StringComparer.Ordinal)
            .SelectMany(entry => entry.Value.Match(place => new[] { place }, _ => Array.Empty<StoredPlace>()));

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
        var read = 0;
        while (read < body.Length)
            read += await Brought(
                held,
                body.AsMemory(read),
                place.Offset + read
            );
        return body;
    }

    /// <summary>How many bytes one read brought; a file that ends before them throws.</summary>
    private async Task<int> Brought(SafeFileHandle file, Memory<byte> into, long offset)
    {
        var read = await RandomAccess.ReadAsync(file, into, offset);
        return read > 0
            ? read
            : throw new EndOfStreamException($"The files of {type.Value} end before the bytes their index or log names.");
    }
}
