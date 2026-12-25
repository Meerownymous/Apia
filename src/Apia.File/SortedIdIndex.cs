using System.Buffers.Text;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Unicode;
using Microsoft.Win32.SafeHandles;
using OneOf;
using Apia.Memory.Store;

namespace Apia.File;

/// <summary>An index of ids on disk, sorted and with lines of equal length.</summary>
public sealed class SortedIdIndex(string directory, string entity)
    : IdIndexEnvelope(
        ids => Places(directory, entity, ids),
        () => Entities(directory, entity),
        (changes, sequence, waitingSequence) => MergeSteps(directory, entity, changes, sequence, waitingSequence)
    )
{
    // The number of digits of the largest long, of the largest int and of an id.
    private const int LONG_DIGITS = 19;
    private const int INT_DIGITS = 10;
    private const int ID_DIGITS = 32;
    // A number of the head line, with the space or newline after it.
    private const int HEAD_FIELD_BYTES = LONG_DIGITS + 1;
    // The head line has four numbers: the count of entities, the bytes they take, the generation of this state and the
    // generation of the file with the entities.
    private const int HEAD_BYTES = 4 * HEAD_FIELD_BYTES;
    // An index line has an id, a version, an offset and a length, each with the space or newline after it.
    private const int VERSION_START = ID_DIGITS + 1;
    private const int OFFSET_START = VERSION_START + ID_DIGITS + 1;
    private const int LENGTH_START = OFFSET_START + LONG_DIGITS + 1;
    private const int ENTRY_BYTES = LENGTH_START + INT_DIGITS + 1;
    // A read or a compaction moves at most this many neighbouring bytes at once.
    private const int CHUNK_BYTES = 1 << 20;
    // A read or a merge holds at most this many index lines at once.
    private const int MAX_BLOCK_LINES = 4096;
    // The first read of a stream takes this many index lines, and each later read takes twice as many, up to a block.
    // So the first entity arrives after a short read.
    private const int FIRST_BLOCK_LINES = 64;
    // Up to this many ids, each is searched on its own. More are found in one walk through the index.
    private const int MAX_SEARCHED_IDS = 256;

    private static async Task<IndexedPlaces> Places(string directory, string entity, IReadOnlyCollection<Guid> ids) =>
        HasNoIndex(directory, entity)
            ? new IndexedPlaces(EmptyHead().Generation, new Dictionary<Guid, StoredPlace>())
            : await Located(directory, entity, ids);

    private static async Task<IndexedBodies> Entities(string directory, string entity) =>
        HasNoIndex(directory, entity)
            ? new IndexedBodies(EmptyHead().Generation, AsyncEnumerable.Empty<StoredEntity>())
            : await Streaming(directory, entity);

    /// <summary>The head of an index that is not written yet and has no entities.</summary>
    private static IndexHead EmptyHead() => new(0, 0, 0, 1);

    /// <summary>The places of these ids in the index.</summary>
    private static async Task<IndexedPlaces> Located(string directory, string entity, IReadOnlyCollection<Guid> ids)
    {
        await using var stream = Opened(
            IndexFile(directory, entity)
        );
        var head = Heading(entity, stream);
        return new IndexedPlaces(
            head.Generation,
            ids.Count > MAX_SEARCHED_IDS
                ? await Walked(directory, entity, stream, head, ids)
                : Halved(directory, entity, stream, head, ids)
        );
    }

    /// <summary>The entities of an existing index, streamed from its files.</summary>
    private static async Task<IndexedBodies> Streaming(string directory, string entity)
    {
        var stream = Opened(
            IndexFile(directory, entity)
        );
        try
        {
            var head = Heading(entity, stream);
            return new IndexedBodies(
                head.Generation,
                Streamed(
                    directory,
                    entity,
                    stream,
                    head,
                    Handle(
                        Bodies(directory, entity, head.BodiesGeneration)
                    )
                )
            );
        }
        catch
        {
            await stream.DisposeAsync();
            throw;
        }
    }

    private static async Task<IReadOnlyCollection<OneOf<PendingMove, Erasure, Leftover>>> MergeSteps(
        string directory,
        string entity,
        IEnumerable<OneOf<EntitySave, EntityRemoval>> changes,
        long sequence,
        long waitingSequence
    )
    {
        var sortedChanges = Sorted(changes);
        Directory.CreateDirectory(directory);
        return await (
            HasNoIndex(directory, entity) ? Appended(directory, entity, Stream.Null, EmptyHead(), sortedChanges, sequence) : MergedOver(directory, entity, sortedChanges, sequence, waitingSequence)
        );
    }

    /// <summary>The steps that merge the changes into the existing index.</summary>
    private static async Task<IReadOnlyCollection<OneOf<PendingMove, Erasure, Leftover>>> MergedOver(
        string directory,
        string entity,
        IReadOnlyList<IndexChange> sortedChanges,
        long sequence,
        long waitingSequence
    )
    {
        await using var oldIndex = Opened(
            IndexFile(directory, entity)
        );
        var head = Heading(entity, oldIndex);
        // Each rewrite leaves old bytes behind. Once those outweigh the current entities, the file is copied without
        // them. This keeps the cost of a change constant on average.
        return await (
            (
                System.IO.File.Exists(
                    Bodies(directory, entity, head.BodiesGeneration)
                )
                    ? new FileInfo(
                        Bodies(directory, entity, head.BodiesGeneration)
                    ).Length
                    : 0
            ) > 2 * head.Live
                ? Compacted(
                    directory,
                    entity,
                    oldIndex,
                    head,
                    sortedChanges,
                    sequence,
                    new Readers(
                        directory,
                        entity,
                        Math.Max(waitingSequence, head.Generation)
                    )
                )
                : Appended(directory, entity, oldIndex, head, sortedChanges, sequence)
        );
    }

    /// <summary>Whether there is no index yet.</summary>
    private static bool HasNoIndex(string directory, string entity) =>
        !System.IO.File.Exists(
            IndexFile(directory, entity)
        );

    /// <summary>The path of the index.</summary>
    private static string IndexFile(string directory, string entity) => Path.Combine(directory, $"{entity}.ids");

    /// <summary>An index opened for reading.</summary>
    private static FileStream Opened(string path) =>
        new(path, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete);

    /// <summary>The file with the entities, opened for reading while others append to it.</summary>
    private static SafeFileHandle Handle(string path) =>
        System.IO.File.OpenHandle(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);

    /// <summary>The path of the file with the entities of this generation.</summary>
    private static string Bodies(string directory, string entity, long generation) => Path.Combine(directory, $"{entity}.{generation}.bodies");

    /// <summary>Every entity of a state, read from these files, which are closed at the end of the stream.</summary>
    private static async IAsyncEnumerable<StoredEntity> Streamed(string directory, string entity, Stream stream, IndexHead head, SafeFileHandle held)
    {
        try
        {
            var bodies = Bodies(directory, entity, head.BodiesGeneration);
            var room = new byte[CHUNK_BYTES];
            await foreach (var block in Blocks(stream, head.Count))
            {
                var places = Indexed(entity, block);
                foreach (var run in Runs(places))
                {
                    var runBytes = Room(room, run.Length);
                    await Fill(entity, held, run.Offset, runBytes);
                    foreach (var (place, body) in Sliced(places, run, runBytes))
                        yield return new StoredEntity(
                            place.Id,
                            new StoredPlace(bodies, place.Version, place.Offset, place.Length),
                            body
                        );
                }
            }
        }
        finally
        {
            held.Dispose();
            await stream.DisposeAsync();
        }
    }

    /// <summary>The head of the index, read from its first line.</summary>
    // These few bytes are read on this thread, for handing them to another one takes longer.
    private static IndexHead Heading(string entity, Stream file)
    {
        var head = new byte[HEAD_BYTES];
        file.Seek(0, SeekOrigin.Begin);
        file.ReadExactly(head);
        return new IndexHead(
            Number(
                entity,
                head.AsSpan(0, LONG_DIGITS)
            ),
            Number(
                entity,
                head.AsSpan(HEAD_FIELD_BYTES, LONG_DIGITS)
            ),
            Number(
                entity,
                head.AsSpan(2 * HEAD_FIELD_BYTES, LONG_DIGITS)
            ),
            Number(
                entity,
                head.AsSpan(3 * HEAD_FIELD_BYTES, LONG_DIGITS)
            )
        );
    }

    /// <summary>
    /// The places of these ids, found by binary search, without the ids that the index does not have.
    /// </summary>
    private static IReadOnlyDictionary<Guid, StoredPlace> Halved(string directory, string entity, Stream file, IndexHead head, IReadOnlyCollection<Guid> ids)
    {
        var places = new Dictionary<Guid, StoredPlace>();
        foreach (var id in ids.Distinct())
            Halved(directory, entity, file, head, id)
                .Switch(place => places.Add(id, place), _ => { });
        return places;
    }

    /// <summary>
    /// The places of these ids, found in one walk through the index, without the ids that it does not have.
    /// </summary>
    private static async Task<IReadOnlyDictionary<Guid, StoredPlace>> Walked(string directory, string entity, Stream file, IndexHead head, IReadOnlyCollection<Guid> ids)
    {
        var wantedIds = ids.Distinct()
            .Select(id => id.ToString("N"))
            .Order(StringComparer.Ordinal)
            .Select(Encoding.ASCII.GetBytes)
            .ToList();
        var places = new Dictionary<Guid, StoredPlace>();
        var next = 0;
        await foreach (var block in Blocks(file, head.Count))
            for (var line = 0; line < block.Length / ENTRY_BYTES && next < wantedIds.Count; line++)
            {
                while (next < wantedIds.Count && block.Span.Slice(ENTRY_BYTES * line, ID_DIGITS)
                    .SequenceCompareTo(wantedIds[next]) > 0
                )
                    next++;
                if (next < wantedIds.Count && block.Span.Slice(ENTRY_BYTES * line, ID_DIGITS)
                    .SequenceEqual(wantedIds[next])
                )
                {
                    var place = Place(
                        entity,
                        block.Span.Slice(ENTRY_BYTES * line, ENTRY_BYTES)
                    );
                    places.Add(
                        place.Id,
                        new StoredPlace(
                            Bodies(directory, entity, head.BodiesGeneration),
                            place.Version,
                            place.Offset,
                            place.Length
                        )
                    );
                    next++;
                }
            }
        return places;
    }

    /// <summary>The place of this id, found by binary search, or <see cref="NotFound"/>.</summary>
    private static OneOf<StoredPlace, NotFound> Halved(string directory, string entity, Stream file, IndexHead head, Guid id)
    {
        var wantedId = Encoding.ASCII.GetBytes(
            id.ToString("N")
        );
        var line = new byte[ENTRY_BYTES];
        var firstLine = 0L;
        var lastLine = head.Count - 1;
        OneOf<StoredPlace, NotFound> place = new NotFound(id);
        while (firstLine <= lastLine && place.Match(static _ => false, static notFound => true))
        {
            var middle = (firstLine + lastLine) / 2;
            file.Seek(HEAD_BYTES + ENTRY_BYTES * middle, SeekOrigin.Begin);
            file.ReadExactly(line);
            var against = line.AsSpan(0, ID_DIGITS)
                .SequenceCompareTo(wantedId);
            if (against == 0)
                place = new StoredPlace(
                    Bodies(directory, entity, head.BodiesGeneration),
                    Id(
                        entity,
                        line.AsSpan(VERSION_START, ID_DIGITS)
                    ),
                    Offset(entity, line),
                    Length(entity, line)
                );
            else if (against < 0)
                firstLine = middle + 1;
            else
                lastLine = middle - 1;
        }
        return place;
    }

    /// <summary>The index lines after the head, in blocks that double in size up to a limit.</summary>
    // A block is valid only until the next one is read.
    private static async IAsyncEnumerable<ReadOnlyMemory<byte>> Blocks(Stream file, long count)
    {
        var block = new byte[ENTRY_BYTES * Math.Min(count, MAX_BLOCK_LINES)];
        file.Seek(HEAD_BYTES, SeekOrigin.Begin);
        for (long left = count, lines = FIRST_BLOCK_LINES; left > 0; left -= lines, lines = Math.Min(lines * 2, MAX_BLOCK_LINES))
        {
            var blockBytes = block.AsMemory(
                0,
                ENTRY_BYTES * (int)Math.Min(left, lines)
            );
            await file.ReadExactlyAsync(blockBytes);
            yield return blockBytes;
        }
    }

    /// <summary>The places that the lines of this block name.</summary>
    private static IReadOnlyList<BodyPlace> Indexed(string entity, ReadOnlyMemory<byte> block) =>
        Enumerable.Range(0, block.Length / ENTRY_BYTES)
            .Select(line =>
                Place(
                    entity,
                    block.Span.Slice(ENTRY_BYTES * line, ENTRY_BYTES)
                )
            ).ToList();

    /// <summary>The place an index line names.</summary>
    private static BodyPlace Place(string entity, ReadOnlySpan<byte> line) =>
        new(
            Id(entity, line[..ID_DIGITS]),
            Id(
                entity,
                line.Slice(VERSION_START, ID_DIGITS)
            ),
            Offset(entity, line),
            Length(entity, line)
        );

    /// <summary>Where the bytes of the entity on this line start.</summary>
    private static long Offset(string entity, ReadOnlySpan<byte> line) =>
        Number(
            entity,
            line.Slice(OFFSET_START, LONG_DIGITS)
        );

    /// <summary>How many bytes the entity on this line takes.</summary>
    private static int Length(string entity, ReadOnlySpan<byte> line) =>
        (int)Number(
            entity,
            line.Slice(LENGTH_START, INT_DIGITS)
        );

    /// <summary>Id written as these 32 hexadecimal digits.</summary>
    // Throws if they are no id.
    private static Guid Id(string entity, ReadOnlySpan<byte> digits) =>
        Utf8Parser.TryParse(digits, out Guid id, out var digitCount, 'N') && digitCount == digits.Length
            ? id
            : throw new InvalidOperationException($"The index of {entity} holds a line whose id is no id.");

    /// <summary>Number written as these decimal digits.</summary>
    // Throws if they are no number.
    private static long Number(string entity, ReadOnlySpan<byte> digits) =>
        Utf8Parser.TryParse(digits, out long number, out var digitCount) && digitCount == digits.Length
            ? number
            : throw new InvalidOperationException($"The index of {entity} holds a number that is no number.");

    /// <summary>Fills the given memory with the bytes of the file from this offset on.</summary>
    private static async Task Fill(string entity, SafeFileHandle file, long offset, Memory<byte> into)
    {
        var readBytes = 0;
        while (readBytes < into.Length)
            readBytes += await Brought(entity, file, into[readBytes..], offset + readBytes);
    }

    /// <summary>The start of the given buffer in this length, or a new buffer if it is too small.</summary>
    private static Memory<byte> Room(byte[] room, int length) =>
        length <= room.Length ? room.AsMemory(0, length) : new byte[length];

    /// <summary>Number of bytes one read brought.</summary>
    // Throws if the file ends too early.
    private static async Task<int> Brought(string entity, SafeFileHandle file, Memory<byte> into, long offset)
    {
        var readBytes = await RandomAccess.ReadAsync(file, into, offset);
        return readBytes > 0
            ? readBytes
            : throw new EndOfStreamException($"The bodies of {entity} end before the bytes their index names.");
    }

    /// <summary>The places, grouped into runs of neighbouring bytes.</summary>
    // A run is longer than a chunk only if a single entity is.
    private static IReadOnlyList<StoredRun> Runs(IReadOnlyList<BodyPlace> places)
    {
        var runs = new List<StoredRun>();
        foreach (var (place, at) in places.Select((place, at) => (place, at)))
            if (runs.Count > 0 && Adjoins(runs[^1], place.Offset, place.Length + 1))
                runs[^1] = Extended(runs[^1], place.Length + 1);
            else
                runs.Add(
                    new StoredRun(place.Offset, place.Length + 1, at, 1)
                );
        return runs;
    }

    /// <summary>The bytes of each place in this run.</summary>
    private static IEnumerable<(BodyPlace Place, byte[] Body)> Sliced(
        IReadOnlyList<BodyPlace> places,
        StoredRun run,
        Memory<byte> runBytes
    ) =>
        places
            .Skip(run.First)
            .Take(run.Count)
            .Select(place => (place, runBytes.Slice((int)(place.Offset - run.Offset), place.Length)
                .ToArray()
            ));

    /// <summary>Whether these bytes follow directly after the run and still fit into its chunk.</summary>
    private static bool Adjoins(StoredRun run, long offset, int length) =>
        run.Offset + run.Length == offset && run.Length + length <= CHUNK_BYTES;

    /// <summary>The run with the bytes of one more entity.</summary>
    private static StoredRun Extended(StoredRun run, int length) =>
        run with { Length = run.Length + length, Count = run.Count + 1 };

    /// <summary>Every changed id once, in the order of the index.</summary>
    // If an id changed twice, the last change counts.
    private static IReadOnlyList<IndexChange> Sorted(IEnumerable<OneOf<EntitySave, EntityRemoval>> changes)
    {
        var latestBodies = new Dictionary<Guid, OneOf<FreshBody, None>>(
            changes.TryGetNonEnumeratedCount(out var count) ? count : 0
        );
        foreach (var change in changes)
            change.Switch(
                saved => latestBodies[saved.Id] = new FreshBody(saved.Id, saved.Version, saved.Body),
                removed => latestBodies[removed.Id] = new None(typeof(FreshBody))
            );
        // A Guid sorts the same as its 32 hexadecimal digits, so the ids are sorted before they are written as digits.
        return latestBodies
            .OrderBy(change => change.Key)
            .Select(change =>
                new IndexChange(
                    Digits(change.Key),
                    change.Value
                )
            ).ToList();
    }

    /// <summary>The id as the 32 hexadecimal digits of an index line.</summary>
    private static byte[] Digits(Guid id)
    {
        var digits = new byte[ID_DIGITS];
        Utf8Formatter.TryFormat(id, digits, out _, 'N');
        return digits;
    }

    /// <summary>Walks through the old index and the changes together, in the order of the ids.</summary>
    // Unchanged lines go to keep, saved entities to emit, and replaced lines to replace.
    private static async Task Walk(
        Stream oldIndex,
        long count,
        IReadOnlyList<IndexChange> changes,
        Func<ReadOnlyMemory<byte>, Task> keep,
        Func<FreshBody, Task> emit,
        Action<ReadOnlyMemory<byte>> replace
    )
    {
        var change = 0;
        await foreach (var block in Blocks(oldIndex, count))
        {
            var lines = block.Length / ENTRY_BYTES;
            var start = 0;
            var line = 0;
            while (line < lines)
            {
                var against = Order(block, line, changes, change);
                if (against < 0)
                {
                    line = change < changes.Count ? line + 1 : lines;
                    continue;
                }
                await Keep(block, start, line, keep);
                if (against == 0)
                    replace(
                        block.Slice(ENTRY_BYTES * line++, ENTRY_BYTES)
                    );
                await Emit(changes[change++], emit);
                start = line;
            }
            await Keep(block, start, lines, keep);
        }
        while (change < changes.Count)
            await Emit(changes[change++], emit);
    }

    /// <summary>Which comes first in the index: below zero the line, above zero the change.</summary>
    // Zero means that both have the same id.
    private static int Order(ReadOnlyMemory<byte> block, int line, IReadOnlyList<IndexChange> changes, int change) =>
        change < changes.Count
            ? block.Span.Slice(ENTRY_BYTES * line, ID_DIGITS)
                .SequenceCompareTo(changes[change].Id)
            : -1;

    /// <summary>Passes the lines from start to end to keep, if there are any.</summary>
    private static Task Keep(ReadOnlyMemory<byte> block, int start, int end, Func<ReadOnlyMemory<byte>, Task> keep) =>
        end > start
            ? keep(
                block.Slice(ENTRY_BYTES * start, ENTRY_BYTES * (end - start))
            )
            : Task.CompletedTask;

    /// <summary>Passes a saved entity to emit and ignores a removal.</summary>
    private static Task Emit(IndexChange change, Func<FreshBody, Task> emit) =>
        change.Entry.Match(emit, _ => Task.CompletedTask);

    /// <summary>The pending index, once the saved entities are appended to the file with the entities.</summary>
    private static async Task<IReadOnlyCollection<OneOf<PendingMove, Erasure, Leftover>>> Appended(
        string directory,
        string entity,
        Stream oldIndex,
        IndexHead head,
        IReadOnlyList<IndexChange> changes,
        long sequence
    )
    {
        long offset;
        // The flush also covers earlier erasures in this file.
        await using (var bodies = new FileStream(
            Bodies(directory, entity, head.BodiesGeneration),
            FileMode.OpenOrCreate,
            FileAccess.Write,
            FileShare.ReadWrite | FileShare.Delete
        ))
        {
            offset = bodies.Seek(0, SeekOrigin.End);
            foreach (var freshBody in changes.SelectMany(change => change.Entry.Match(body => new[] { body }, _ => Array.Empty<FreshBody>())))
                await Append(bodies, freshBody.Body);
            bodies.Flush(flushToDisk: true);
        }
        var line = new byte[ENTRY_BYTES];
        return
        [
            await Pending(
                directory,
                entity,
                oldIndex,
                head,
                changes,
                (index, lines) =>
                    index.WriteAsync(lines)
                        .AsTask(),
                async (index, freshBody) =>
                {
                    await index.WriteAsync(
                        Spelled(entity, line, freshBody, offset)
                    );
                    offset += freshBody.Body.Length + 1;
                },
                sequence,
                head.BodiesGeneration
            )
        ];
    }

    /// <summary>
    /// The steps that replace the file with a copy of only the current entities, together with a new index.
    /// </summary>
    private static async Task<IReadOnlyCollection<OneOf<PendingMove, Erasure, Leftover>>> Compacted(
        string directory,
        string entity,
        Stream oldIndex,
        IndexHead head,
        IReadOnlyList<IndexChange> changes,
        long sequence,
        Readers waiting
    )
    {
        var pendingPath = PendingPath(directory, entity);
        try
        {
            PendingMove move;
            await using (var copy = new FileStream(pendingPath, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                // This file always exists here, for only a file that has grown too large is compacted.
                using var held = Handle(
                    Bodies(directory, entity, head.BodiesGeneration)
                );
                var run = new StoredRun(0, 0, 0, 0);
                var offset = 0L;
                var relocatedLines = new byte[ENTRY_BYTES * MAX_BLOCK_LINES];
                var room = new byte[CHUNK_BYTES];
                move = await Pending(
                    directory,
                    entity,
                    oldIndex,
                    head,
                    changes,
                    async (index, lines) =>
                    {
                        foreach (var line in Enumerable.Range(0, lines.Length / ENTRY_BYTES))
                        {
                            var stored = Offset(
                                entity,
                                lines.Span.Slice(ENTRY_BYTES * line, ENTRY_BYTES)
                            );
                            var length = Length(
                                entity,
                                lines.Span.Slice(ENTRY_BYTES * line, ENTRY_BYTES)
                            ) + 1;
                            if (!Adjoins(run, stored, length))
                            {
                                await Copy(entity, copy, held, run, room);
                                run = new StoredRun(stored, 0, 0, 0);
                            }
                            run = Extended(run, length);
                            Relocate(
                                entity,
                                lines.Span.Slice(ENTRY_BYTES * line, ENTRY_BYTES),
                                relocatedLines.AsSpan(ENTRY_BYTES * line, ENTRY_BYTES),
                                offset
                            );
                            offset += length;
                        }
                        await index.WriteAsync(
                            relocatedLines.AsMemory(0, lines.Length)
                        );
                    },
                    async (index, freshBody) =>
                    {
                        await Copy(entity, copy, held, run, room);
                        run = new StoredRun(0, 0, 0, 0);
                        await Append(copy, freshBody.Body);
                        await index.WriteAsync(
                            Spelled(entity, relocatedLines, freshBody, offset)
                        );
                        offset += freshBody.Body.Length + 1;
                    },
                    sequence,
                    sequence
                );
                await Copy(entity, copy, held, run, room);
                copy.Flush(flushToDisk: true);
            }
            // Readers of the old state still need the old file, so it is deleted once they have finished.
            return
            [
                new PendingMove(
                    pendingPath,
                    Bodies(directory, entity, sequence)
                ),
                move,
                new Leftover(
                    Bodies(directory, entity, head.BodiesGeneration),
                    waiting
                )
            ];
        }
        catch
        {
            Discard(pendingPath);
            throw;
        }
    }

    /// <summary>Copies the bytes of this run into the copy, through the given buffer.</summary>
    private static async Task Copy(string entity, Stream copy, SafeFileHandle held, StoredRun run, byte[] room)
    {
        var runBytes = Room(room, run.Length);
        await Fill(entity, held, run.Offset, runBytes);
        await copy.WriteAsync(runBytes);
    }

    /// <summary>Copies an index line and writes the new offset of its entity into it.</summary>
    private static void Relocate(string entity, ReadOnlySpan<byte> line, Span<byte> into, long offset)
    {
        line.CopyTo(into);
        Spell(
            entity,
            into.Slice(OFFSET_START, LONG_DIGITS),
            $"{offset:D19}"
        );
    }

    /// <summary>An index line for a saved entity at this offset, written into the given bytes.</summary>
    private static ReadOnlyMemory<byte> Spelled(string entity, byte[] into, FreshBody freshBody, long offset)
    {
        Spell(
            entity,
            into.AsSpan(0, ENTRY_BYTES),
            $"{freshBody.Id:N} {freshBody.Version:N} {offset:D19} {freshBody.Body.Length:D10}\n"
        );
        return into.AsMemory(0, ENTRY_BYTES);
    }

    /// <summary>A new index, written to a pending file and flushed to the disk.</summary>
    private static async Task<PendingMove> Pending(
        string directory,
        string entity,
        Stream oldIndex,
        IndexHead head,
        IReadOnlyList<IndexChange> changes,
        Func<Stream, ReadOnlyMemory<byte>, Task> keep,
        Func<Stream, FreshBody, Task> emit,
        long sequence,
        long bodies
    )
    {
        var pendingPath = PendingPath(directory, entity);
        try
        {
            await using var index = new FileStream(pendingPath, FileMode.Create, FileAccess.Write, FileShare.None, CHUNK_BYTES);
            var count = head.Count;
            var live = head.Live;
            index.Seek(HEAD_BYTES, SeekOrigin.Begin);
            await Walk(
                oldIndex,
                head.Count,
                changes,
                lines => keep(index, lines),
                async body =>
                {
                    count++;
                    live += body.Body.Length + 1;
                    await emit(index, body);
                },
                line =>
                {
                    count--;
                    live -= Length(entity, line.Span) + 1;
                }
            );
            index.Seek(0, SeekOrigin.Begin);
            await index.WriteAsync(
                Encoding.ASCII.GetBytes($"{count:D19} {live:D19} {sequence:D19} {bodies:D19}\n")
            );
            index.Flush(flushToDisk: true);
            return new PendingMove(
                pendingPath,
                IndexFile(directory, entity)
            );
        }
        catch
        {
            Discard(pendingPath);
            throw;
        }
    }

    /// <summary>A path for a pending file that no other file has.</summary>
    private static string PendingPath(string directory, string entity) => Path.Combine(directory, $"{entity}.{Guid.NewGuid():N}.pending");

    /// <summary>Writes this text into these bytes, which it has to fill completely.</summary>
    private static void Spell(string entity, Span<byte> into, [InterpolatedStringHandlerArgument(nameof(into))] ref Utf8.TryWriteInterpolatedStringHandler text)
    {
        if (!Utf8.TryWrite(into, ref text, out var writtenBytes) || writtenBytes != into.Length)
            throw new InvalidOperationException(
                $"A line of the index of {entity} came out at {writtenBytes} bytes where it takes {into.Length}."
            );
    }

    /// <summary>Appends the bytes of an entity as a line.</summary>
    private static async Task Append(Stream file, byte[] body)
    {
        await file.WriteAsync(body);
        file.WriteByte((byte)'\n');
    }

    /// <summary>Deletes a pending file.</summary>
    // If the system refuses, the file stays.
    private static void Discard(string target)
    {
        try
        {
            System.IO.File.Delete(target);
        }
        catch (IOException)
        {
            // No index names the file, so it does no harm if it stays.
        }
        catch (UnauthorizedAccessException)
        {
        }
    }

    /// <summary>The bytes of a saved entity, with its id and version.</summary>
    private sealed record FreshBody(Guid Id, Guid Version, byte[] Body);

    /// <summary>A changed id as digits, with the saved entity or None if it was removed.</summary>
    private sealed record IndexChange(byte[] Id, OneOf<FreshBody, None> Entry);

    /// <summary>The place of one entity in the file, with its id and version.</summary>
    private sealed record BodyPlace(Guid Id, Guid Version, long Offset, int Length);

    /// <summary>Neighbouring bytes of the file, and the places that they cover.</summary>
    private readonly record struct StoredRun(long Offset, int Length, int First, int Count);

    /// <summary>The head of an index: the count of entities, the bytes they take, and the two generations.</summary>
    private sealed record IndexHead(long Count, long Live, long Generation, long BodiesGeneration);
}
