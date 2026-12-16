using System.Buffers.Text;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Unicode;
using Microsoft.Win32.SafeHandles;
using OneOf;
using Apia.Memory.Store;

namespace Apia.File;

/// <summary>
/// An index of the ids of entities, sorted and of a fixed width; a directory in the format of an earlier version
/// throws InvalidOperationException.
/// </summary>
/// <param name="entity">The name its files start with.</param>
public sealed class SortedIdIndex(string directory, string entity)
    : IdIndexEnvelope(
        ids => Places(directory, entity, ids),
        () => Entities(directory, entity),
        (changes, sequence, waitingSequence) => MergeSteps(directory, entity, changes, sequence, waitingSequence)
    )
{
    // The digits of the widest long, of the widest int and of an id.
    private const int LONG_DIGITS = 19;
    private const int INT_DIGITS = 10;
    private const int ID_DIGITS = 32;
    // A number of the head line and the space or newline behind it.
    private const int HEAD_FIELD_BYTES = LONG_DIGITS + 1;
    // The head line: the count of entities, the bytes their bodies take, the generation of this state and the
    // generation of the bodies it names.
    private const int HEAD_BYTES = 4 * HEAD_FIELD_BYTES;
    // An index line: id, version, offset and length, each with the space or newline behind it.
    private const int VERSION_START = ID_DIGITS + 1;
    private const int OFFSET_START = VERSION_START + ID_DIGITS + 1;
    private const int LENGTH_START = OFFSET_START + LONG_DIGITS + 1;
    private const int ENTRY_BYTES = LENGTH_START + INT_DIGITS + 1;
    // The most bytes of adjoining entities a read or a compaction moves at once.
    private const int CHUNK_BYTES = 1 << 20;
    // The most index lines a read or a merge holds at once.
    private const int MAX_BLOCK_LINES = 4096;
    // The index lines the first read of a stream holds; each read after it holds twice as many, up to a block,
    // so a stream yields its first entity after a short read.
    private const int FIRST_BLOCK_LINES = 64;
    // The most ids whose places are searched for one by one; more are found in one walk over the index.
    private const int MAX_SEARCHED_IDS = 256;

    private static async Task<IndexedPlaces> Places(string directory, string entity, IReadOnlyCollection<Guid> ids) =>
        Absent(directory, entity)
            ? new IndexedPlaces(EmptyHead().Generation, new Dictionary<Guid, StoredPlace>())
            : await Located(directory, entity, ids);

    private static async Task<IndexedBodies> Entities(string directory, string entity) =>
        Absent(directory, entity)
            ? new IndexedBodies(EmptyHead().Generation, AsyncEnumerable.Empty<StoredEntity>())
            : await Streaming(directory, entity);

    /// <summary>The head where no index is written yet: no entities, the first generation's bodies.</summary>
    private static IndexHead EmptyHead() => new(0, 0, 0, 1);

    /// <summary>Where the index says each of these ids lies.</summary>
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

    /// <summary>The entities of an index that is there, streamed from its files.</summary>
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
            Absent(directory, entity) ? Appended(directory, entity, Stream.Null, EmptyHead(), sortedChanges, sequence) : MergedOver(directory, entity, sortedChanges, sequence, waitingSequence)
        );
    }

    /// <summary>The changes merged into the index that is there.</summary>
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
        // Rewrites leave the bytes they replaced behind; once those outweigh the live entities, the bodies
        // are copied afresh, byte for byte, which keeps the cost of a change constant on average.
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

    /// <summary>Whether no index is written here; files in an earlier format throw.</summary>
    private static bool Absent(string directory, string entity)
    {
        var absent = !System.IO.File.Exists(
            IndexFile(directory, entity)
        );
        if (absent && System.IO.File.Exists(
            SingleFile(directory, entity)
        ))
            throw new InvalidOperationException(
                $"{SingleFile(directory, entity)} holds the whole of {entity}, index and entities, in one file, which is how "
                + "an earlier version of this backend stored an entity. This one keeps the index in "
                + $"{Path.GetFileName(IndexFile(directory, entity))} and appends entities to {entity}.<generation>.bodies, so that a "
                + "commit writes only what it changed, and it leaves a file it cannot read where it stands."
            );
        if (absent && System.IO.File.Exists(
            SingleDocument(directory, entity)
        ))
            throw new InvalidOperationException(
                $"{SingleDocument(directory, entity)} holds the whole of {entity} in one JSON document, which is how an "
                + "earlier version of this backend stored an entity. This one keeps an index in "
                + $"{Path.GetFileName(IndexFile(directory, entity))}, so that a read of one entity reads that entity's own bytes, "
                + "and it leaves a document it cannot read where it stands."
            );
        return absent;
    }

    /// <summary>The path of the index.</summary>
    private static string IndexFile(string directory, string entity) => Path.Combine(directory, $"{entity}.index");

    /// <summary>The path of the one file in which an earlier version kept the index and the entities.</summary>
    private static string SingleFile(string directory, string entity) => Path.Combine(directory, $"{entity}.entities");

    /// <summary>The path of the one JSON document in which an earlier version kept the entities.</summary>
    private static string SingleDocument(string directory, string entity) => Path.Combine(directory, $"{entity}.json");

    /// <summary>An index opened for reading.</summary>
    private static FileStream Opened(string path) =>
        new(path, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete);

    /// <summary>Bodies opened for reading beside a writer that appends to them.</summary>
    private static SafeFileHandle Handle(string path) =>
        System.IO.File.OpenHandle(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);

    /// <summary>The bodies of this generation.</summary>
    private static string Bodies(string directory, string entity, long generation) => Path.Combine(directory, $"{entity}.{generation}.bodies");

    /// <summary>
    /// Every entity of a state, read from these files front to back, which it lets go of at the end of the
    /// stream.
    /// </summary>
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

    /// <summary>The head of the index as its first line says.</summary>
    // Its few bytes are read on this thread, as an index line is: handing them to another one takes longer.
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

    /// <summary>Where the index says each of these ids lies, found by binary search, for the ids it names.</summary>
    private static IReadOnlyDictionary<Guid, StoredPlace> Halved(string directory, string entity, Stream file, IndexHead head, IReadOnlyCollection<Guid> ids)
    {
        var places = new Dictionary<Guid, StoredPlace>();
        foreach (var id in ids.Distinct())
            Halved(directory, entity, file, head, id)
                .Switch(place => places.Add(id, place), _ => { });
        return places;
    }

    /// <summary>Where the index says each of these ids lies, found in one walk over it, for the ids it names.</summary>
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

    /// <summary>Where the index says this id lies, found by binary search, or <see cref="NotFound"/>.</summary>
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

    /// <summary>
    /// The lines below the head, front to back, in reads that double up to a block; each read lives until the next.
    /// </summary>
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

    /// <summary>The place each line of this block names, in index order.</summary>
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

    /// <summary>Where the bytes of the entity on this index line start.</summary>
    private static long Offset(string entity, ReadOnlySpan<byte> line) =>
        Number(
            entity,
            line.Slice(OFFSET_START, LONG_DIGITS)
        );

    /// <summary>How many bytes the entity on this index line takes.</summary>
    private static int Length(string entity, ReadOnlySpan<byte> line) =>
        (int)Number(
            entity,
            line.Slice(LENGTH_START, INT_DIGITS)
        );

    /// <summary>The id these 32 hexadecimal digits spell; digits that spell none throw.</summary>
    private static Guid Id(string entity, ReadOnlySpan<byte> digits) =>
        Utf8Parser.TryParse(digits, out Guid id, out var digitCount, 'N') && digitCount == digits.Length
            ? id
            : throw new InvalidOperationException($"The index of {entity} holds a line whose id is no id.");

    /// <summary>The number these decimal digits spell; digits that spell none throw.</summary>
    private static long Number(string entity, ReadOnlySpan<byte> digits) =>
        Utf8Parser.TryParse(digits, out long number, out var digitCount) && digitCount == digits.Length
            ? number
            : throw new InvalidOperationException($"The index of {entity} holds a number that is no number.");

    /// <summary>Fills these bytes with the ones lying from this offset on.</summary>
    private static async Task Fill(string entity, SafeFileHandle file, long offset, Memory<byte> into)
    {
        var readBytes = 0;
        while (readBytes < into.Length)
            readBytes += await Brought(entity, file, into[readBytes..], offset + readBytes);
    }

    /// <summary>The first bytes of the room that hold this many, or bytes of their own where it holds fewer.</summary>
    private static Memory<byte> Room(byte[] room, int length) =>
        length <= room.Length ? room.AsMemory(0, length) : new byte[length];

    /// <summary>How many bytes one read brought; a file that ends before them throws.</summary>
    private static async Task<int> Brought(string entity, SafeFileHandle file, Memory<byte> into, long offset)
    {
        var readBytes = await RandomAccess.ReadAsync(file, into, offset);
        return readBytes > 0
            ? readBytes
            : throw new EndOfStreamException($"The bodies of {entity} end before the bytes their index names.");
    }

    /// <summary>
    /// The places in index order, gathered into runs of adjoining bytes; a run is longer than a chunk only where one
    /// entity is.
    /// </summary>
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

    /// <summary>The bytes of each place of this run, cut from the bytes the run read.</summary>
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

    /// <summary>Whether these bytes start where the run ends and still fit into its chunk.</summary>
    private static bool Adjoins(StoredRun run, long offset, int length) =>
        run.Offset + run.Length == offset && run.Length + length <= CHUNK_BYTES;

    /// <summary>The run reaching over one more entity's bytes.</summary>
    private static StoredRun Extended(StoredRun run, int length) =>
        run with { Length = run.Length + length, Count = run.Count + 1 };

    /// <summary>Every changed id once, in index order, saved or removed; the last change of an id counts.</summary>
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
        // An id compares as its 32 hexadecimal digits do, so the ids sort in index order before they are spelled.
        return latestBodies
            .OrderBy(change => change.Key)
            .Select(change =>
                new IndexChange(
                    Digits(change.Key),
                    change.Value
                )
            ).ToList();
    }

    /// <summary>The 32 hexadecimal digits an index line spells this id in.</summary>
    private static byte[] Digits(Guid id)
    {
        var digits = new byte[ID_DIGITS];
        Utf8Formatter.TryFormat(id, digits, out _, 'N');
        return digits;
    }

    /// <summary>
    /// Walks the old index and the changes together in index order: kept runs go to keep, saved entities to emit,
    /// replaced lines to replace.
    /// </summary>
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

    /// <summary>
    /// The order of the line and the change in the index: below zero where the line comes first, zero where both name
    /// one id.
    /// </summary>
    private static int Order(ReadOnlyMemory<byte> block, int line, IReadOnlyList<IndexChange> changes, int change) =>
        change < changes.Count
            ? block.Span.Slice(ENTRY_BYTES * line, ID_DIGITS)
                .SequenceCompareTo(changes[change].Id)
            : -1;

    /// <summary>Gives the lines from start up to end to keep, where there are any.</summary>
    private static Task Keep(ReadOnlyMemory<byte> block, int start, int end, Func<ReadOnlyMemory<byte>, Task> keep) =>
        end > start
            ? keep(
                block.Slice(ENTRY_BYTES * start, ENTRY_BYTES * (end - start))
            )
            : Task.CompletedTask;

    /// <summary>Gives a saved entity to emit; a removal gives nothing.</summary>
    private static Task Emit(IndexChange change, Func<FreshBody, Task> emit) =>
        change.Entry.Match(emit, _ => Task.CompletedTask);

    /// <summary>The saved entities appended to the bodies, and the index naming them, left pending.</summary>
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
        // The flush carries every byte written into these bodies since the last one, erasures among them.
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
    /// Bodies of the live entities alone and the index naming them, both left pending, with the leftovers of the
    /// replaced bodies.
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
                // Only an index naming bodies is compacted: the first ones lie within twice their own bytes.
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
            // The bodies this state replaces stay for its readers, and go once they have finished.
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

    /// <summary>Copies the bytes of this run from the bodies into the copy, through the room.</summary>
    private static async Task Copy(string entity, Stream copy, SafeFileHandle held, StoredRun run, byte[] room)
    {
        var runBytes = Room(room, run.Length);
        await Fill(entity, held, run.Offset, runBytes);
        await copy.WriteAsync(runBytes);
    }

    /// <summary>Copies an index line and spells the offset its entity takes in a compacted copy into it.</summary>
    private static void Relocate(string entity, ReadOnlySpan<byte> line, Span<byte> into, long offset)
    {
        line.CopyTo(into);
        Spell(
            entity,
            into.Slice(OFFSET_START, LONG_DIGITS),
            $"{offset:D19}"
        );
    }

    /// <summary>The first line of these bytes, spelled to name a saved entity lying at this offset.</summary>
    private static ReadOnlyMemory<byte> Spelled(string entity, byte[] into, FreshBody freshBody, long offset)
    {
        Spell(
            entity,
            into.AsSpan(0, ENTRY_BYTES),
            $"{freshBody.Id:N} {freshBody.Version:N} {offset:D19} {freshBody.Body.Length:D10}\n"
        );
        return into.AsMemory(0, ENTRY_BYTES);
    }

    /// <summary>
    /// An index written beside its target from a walk over the old one, flushed to the disk and left pending.
    /// </summary>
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

    /// <summary>A path beside these files that no other file takes.</summary>
    private static string PendingPath(string directory, string entity) => Path.Combine(directory, $"{entity}.{Guid.NewGuid():N}.pending");

    /// <summary>Spells this text into these bytes, which it fills to the last.</summary>
    private static void Spell(string entity, Span<byte> into, [InterpolatedStringHandlerArgument(nameof(into))] ref Utf8.TryWriteInterpolatedStringHandler text)
    {
        if (!Utf8.TryWrite(into, ref text, out var writtenBytes) || writtenBytes != into.Length)
            throw new InvalidOperationException(
                $"A line of the index of {entity} came out at {writtenBytes} bytes where it takes {into.Length}."
            );
    }

    /// <summary>Appends an entity's bytes as a line of its own.</summary>
    private static async Task Append(Stream file, byte[] body)
    {
        await file.WriteAsync(body);
        file.WriteByte((byte)'\n');
    }

    /// <summary>Deletes a pending file; one the system refuses to delete stays behind, named by no index.</summary>
    private static void Discard(string target)
    {
        try
        {
            System.IO.File.Delete(target);
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }

    /// <summary>The bytes of a saved entity, with the id and version it is stored under.</summary>
    private sealed record FreshBody(Guid Id, Guid Version, byte[] Body);

    /// <summary>A changed id as the index spells it, with the bytes of its saved entity or as removed.</summary>
    private sealed record IndexChange(byte[] Id, OneOf<FreshBody, None> Entry);

    /// <summary>Where one entity lies in the bodies an index line names.</summary>
    private sealed record BodyPlace(Guid Id, Guid Version, long Offset, int Length);

    /// <summary>
    /// Adjoining bytes of the bodies and the places they hold, by their first position in index order and their count.
    /// </summary>
    private readonly record struct StoredRun(long Offset, int Length, int First, int Count);

    /// <summary>
    /// The head of an index: how many entities it names, how many bytes their bodies take, and its generations.
    /// </summary>
    private sealed record IndexHead(long Count, long Live, long Generation, long BodiesGeneration);
}
