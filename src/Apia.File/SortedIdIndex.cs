using System.Buffers.Text;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Unicode;
using Microsoft.Win32.SafeHandles;
using OneOf;
using Apia.Memory.Store;

namespace Apia.File;

/// <summary>Index of ids on disk.</summary>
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
            : await PlacesInIndex(directory, entity, ids);

    private static async Task<IndexedBodies> Entities(string directory, string entity) =>
        HasNoIndex(directory, entity)
            ? new IndexedBodies(EmptyHead().Generation, AsyncEnumerable.Empty<StoredEntity>())
            : await StreamedIndex(directory, entity);

    private static IndexHead EmptyHead() => new(0, 0, 0, 1);

    private static async Task<IndexedPlaces> PlacesInIndex(string directory, string entity, IReadOnlyCollection<Guid> ids)
    {
        await using var stream = Opened(
            IndexFile(directory, entity)
        );
        var head = HeadOfIndex(entity, stream);
        return new IndexedPlaces(
            head.Generation,
            ids.Count > MAX_SEARCHED_IDS
                ? await PlacesByWalk(directory, entity, stream, head, ids)
                : PlacesByBinarySearch(directory, entity, stream, head, ids)
        );
    }

    private static async Task<IndexedBodies> StreamedIndex(string directory, string entity)
    {
        var stream = Opened(
            IndexFile(directory, entity)
        );
        try
        {
            var head = HeadOfIndex(entity, stream);
            return new IndexedBodies(
                head.Generation,
                AllEntitiesOfState(
                    directory,
                    entity,
                    stream,
                    head,
                    FileOpenToAppenders(
                        BodiesPath(directory, entity, head.BodiesGeneration)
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
        var sortedChanges = LastChangesById(changes);
        Directory.CreateDirectory(directory);
        return await (
            HasNoIndex(directory, entity) ? IndexStepAfterAppend(directory, entity, Stream.Null, EmptyHead(), sortedChanges, sequence) : IndexMergeSteps(directory, entity, sortedChanges, sequence, waitingSequence)
        );
    }

    private static async Task<IReadOnlyCollection<OneOf<PendingMove, Erasure, Leftover>>> IndexMergeSteps(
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
        var head = HeadOfIndex(entity, oldIndex);
        // Each rewrite leaves old bytes behind. Once those outweigh the current entities, the file is copied without
        // them. This keeps the cost of a change constant on average.
        return await (
            (
                System.IO.File.Exists(
                    BodiesPath(directory, entity, head.BodiesGeneration)
                )
                    ? new FileInfo(
                        BodiesPath(directory, entity, head.BodiesGeneration)
                    ).Length
                    : 0
            ) > 2 * head.Live
                ? BodyCompactionSteps(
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
                : IndexStepAfterAppend(directory, entity, oldIndex, head, sortedChanges, sequence)
        );
    }

    private static bool HasNoIndex(string directory, string entity) =>
        !System.IO.File.Exists(
            IndexFile(directory, entity)
        );

    private static string IndexFile(string directory, string entity) => Path.Combine(directory, $"{entity}.ids");

    private static FileStream Opened(string path) =>
        new(path, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete);

    private static SafeFileHandle FileOpenToAppenders(string path) =>
        System.IO.File.OpenHandle(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);

    private static string BodiesPath(string directory, string entity, long generation) => Path.Combine(directory, $"{entity}.{generation}.bodies");

    private static async IAsyncEnumerable<StoredEntity> AllEntitiesOfState(string directory, string entity, Stream stream, IndexHead head, SafeFileHandle held)
    {
        // The end of the stream closes the files.
        try
        {
            var bodies = BodiesPath(directory, entity, head.BodiesGeneration);
            var room = new byte[CHUNK_BYTES];
            await foreach (var block in LinesInGrowingBlocks(stream, head.Count))
            {
                var places = PlacesOfLines(entity, block);
                foreach (var run in RunsOfNeighbours(places))
                {
                    var runBytes = BufferOfLength(room, run.Length);
                    await FillFromOffset(entity, held, run.Offset, runBytes);
                    foreach (var (place, body) in BodiesOfRun(places, run, runBytes))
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

    private static IndexHead HeadOfIndex(string entity, Stream file)
    {
        // Read on this thread, for handing a few bytes to another one takes longer.
        var head = new byte[HEAD_BYTES];
        file.Seek(0, SeekOrigin.Begin);
        file.ReadExactly(head);
        return new IndexHead(
            NumberOrThrow(
                entity,
                head.AsSpan(0, LONG_DIGITS)
            ),
            NumberOrThrow(
                entity,
                head.AsSpan(HEAD_FIELD_BYTES, LONG_DIGITS)
            ),
            NumberOrThrow(
                entity,
                head.AsSpan(2 * HEAD_FIELD_BYTES, LONG_DIGITS)
            ),
            NumberOrThrow(
                entity,
                head.AsSpan(3 * HEAD_FIELD_BYTES, LONG_DIGITS)
            )
        );
    }

    private static IReadOnlyDictionary<Guid, StoredPlace> PlacesByBinarySearch(string directory, string entity, Stream file, IndexHead head, IReadOnlyCollection<Guid> ids)
    {
        var places = new Dictionary<Guid, StoredPlace>();
        foreach (var id in ids.Distinct())
            PlaceByBinarySearch(directory, entity, file, head, id)
                .Switch(place => places.Add(id, place), _ => { });
        return places;
    }

    private static async Task<IReadOnlyDictionary<Guid, StoredPlace>> PlacesByWalk(string directory, string entity, Stream file, IndexHead head, IReadOnlyCollection<Guid> ids)
    {
        var wantedIds = ids.Distinct()
            .Select(id => id.ToString("N"))
            .Order(StringComparer.Ordinal)
            .Select(Encoding.ASCII.GetBytes)
            .ToList();
        var places = new Dictionary<Guid, StoredPlace>();
        var next = 0;
        await foreach (var block in LinesInGrowingBlocks(file, head.Count))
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
                            BodiesPath(directory, entity, head.BodiesGeneration),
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

    private static OneOf<StoredPlace, NotFound> PlaceByBinarySearch(string directory, string entity, Stream file, IndexHead head, Guid id)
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
                    BodiesPath(directory, entity, head.BodiesGeneration),
                    IdOrThrow(
                        entity,
                        line.AsSpan(VERSION_START, ID_DIGITS)
                    ),
                    BodyOffset(entity, line),
                    BodyLength(entity, line)
                );
            else if (against < 0)
                firstLine = middle + 1;
            else
                lastLine = middle - 1;
        }
        return place;
    }

    private static async IAsyncEnumerable<ReadOnlyMemory<byte>> LinesInGrowingBlocks(Stream file, long count)
    {
        // A block is valid only until the next one is read.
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

    private static IReadOnlyList<BodyPlace> PlacesOfLines(string entity, ReadOnlyMemory<byte> block) =>
        Enumerable.Range(0, block.Length / ENTRY_BYTES)
            .Select(line =>
                Place(
                    entity,
                    block.Span.Slice(ENTRY_BYTES * line, ENTRY_BYTES)
                )
            ).ToList();

    private static BodyPlace Place(string entity, ReadOnlySpan<byte> line) =>
        new(
            IdOrThrow(entity, line[..ID_DIGITS]),
            IdOrThrow(
                entity,
                line.Slice(VERSION_START, ID_DIGITS)
            ),
            BodyOffset(entity, line),
            BodyLength(entity, line)
        );

    private static long BodyOffset(string entity, ReadOnlySpan<byte> line) =>
        NumberOrThrow(
            entity,
            line.Slice(OFFSET_START, LONG_DIGITS)
        );

    private static int BodyLength(string entity, ReadOnlySpan<byte> line) =>
        (int)NumberOrThrow(
            entity,
            line.Slice(LENGTH_START, INT_DIGITS)
        );

    private static Guid IdOrThrow(string entity, ReadOnlySpan<byte> digits) =>
        Utf8Parser.TryParse(digits, out Guid id, out var digitCount, 'N') && digitCount == digits.Length
            ? id
            : throw new InvalidOperationException($"The index of {entity} holds a line whose id is no id.");

    private static long NumberOrThrow(string entity, ReadOnlySpan<byte> digits) =>
        Utf8Parser.TryParse(digits, out long number, out var digitCount) && digitCount == digits.Length
            ? number
            : throw new InvalidOperationException($"The index of {entity} holds a number that is no number.");

    private static async Task FillFromOffset(string entity, SafeFileHandle file, long offset, Memory<byte> into)
    {
        var readBytes = 0;
        while (readBytes < into.Length)
            readBytes += await ReadLengthOrThrow(entity, file, into[readBytes..], offset + readBytes);
    }

    private static Memory<byte> BufferOfLength(byte[] room, int length) =>
        length <= room.Length ? room.AsMemory(0, length) : new byte[length];

    private static async Task<int> ReadLengthOrThrow(string entity, SafeFileHandle file, Memory<byte> into, long offset)
    {
        var readBytes = await RandomAccess.ReadAsync(file, into, offset);
        return readBytes > 0
            ? readBytes
            : throw new EndOfStreamException($"The bodies of {entity} end before the bytes their index names.");
    }

    private static IReadOnlyList<StoredRun> RunsOfNeighbours(IReadOnlyList<BodyPlace> places)
    {
        // A run is longer than a chunk only if a single entity is.
        var runs = new List<StoredRun>();
        foreach (var (place, at) in places.Select((place, at) => (place, at)))
            if (runs.Count > 0 && FitsBehindRun(runs[^1], place.Offset, place.Length + 1))
                runs[^1] = ExtendedByBody(runs[^1], place.Length + 1);
            else
                runs.Add(new StoredRun(place.Offset, place.Length + 1, at, 1));
        return runs;
    }

    private static IEnumerable<(BodyPlace Place, byte[] Body)> BodiesOfRun(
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

    private static bool FitsBehindRun(StoredRun run, long offset, int length) =>
        run.Offset + run.Length == offset && run.Length + length <= CHUNK_BYTES;

    private static StoredRun ExtendedByBody(StoredRun run, int length) =>
        run with { Length = run.Length + length, Count = run.Count + 1 };

    private static IReadOnlyList<IndexChange> LastChangesById(IEnumerable<OneOf<EntitySave, EntityRemoval>> changes)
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
                    HexDigits(change.Key),
                    change.Value
                )
            ).ToList();
    }

    private static byte[] HexDigits(Guid id)
    {
        var digits = new byte[ID_DIGITS];
        Utf8Formatter.TryFormat(id, digits, out _, 'N');
        return digits;
    }

    private static async Task WalkIndexWithChanges(
        Stream oldIndex,
        long count,
        IReadOnlyList<IndexChange> changes,
        Func<ReadOnlyMemory<byte>, Task> keep,
        Func<FreshBody, Task> emit,
        Action<ReadOnlyMemory<byte>> replace
    )
    {
        var change = 0;
        await foreach (var block in LinesInGrowingBlocks(oldIndex, count))
        {
            var lines = block.Length / ENTRY_BYTES;
            var start = 0;
            var line = 0;
            while (line < lines)
            {
                var against = LineComparedToChange(block, line, changes, change);
                if (against < 0)
                {
                    line = change < changes.Count ? line + 1 : lines;
                    continue;
                }
                await KeepLines(block, start, line, keep);
                if (against == 0)
                    replace(
                        block.Slice(ENTRY_BYTES * line++, ENTRY_BYTES)
                    );
                await EmitIfSaved(changes[change++], emit);
                start = line;
            }
            await KeepLines(block, start, lines, keep);
        }
        while (change < changes.Count)
            await EmitIfSaved(changes[change++], emit);
    }

    private static int LineComparedToChange(ReadOnlyMemory<byte> block, int line, IReadOnlyList<IndexChange> changes, int change) =>
        change < changes.Count
            ? block.Span.Slice(ENTRY_BYTES * line, ID_DIGITS)
                .SequenceCompareTo(changes[change].Id)
            : -1;

    private static Task KeepLines(ReadOnlyMemory<byte> block, int start, int end, Func<ReadOnlyMemory<byte>, Task> keep) =>
        end > start
            ? keep(
                block.Slice(ENTRY_BYTES * start, ENTRY_BYTES * (end - start))
            )
            : Task.CompletedTask;

    private static Task EmitIfSaved(IndexChange change, Func<FreshBody, Task> emit) =>
        change.Entry.Match(emit, _ => Task.CompletedTask);

    private static async Task<IReadOnlyCollection<OneOf<PendingMove, Erasure, Leftover>>> IndexStepAfterAppend(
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
            BodiesPath(directory, entity, head.BodiesGeneration),
            FileMode.OpenOrCreate,
            FileAccess.Write,
            FileShare.ReadWrite | FileShare.Delete
        ))
        {
            offset = bodies.Seek(0, SeekOrigin.End);
            foreach (var freshBody in changes.SelectMany(change => change.Entry.Match(body => new[] { body }, _ => Array.Empty<FreshBody>())))
                await AppendLine(bodies, freshBody.Body);
            bodies.Flush(flushToDisk: true);
        }
        var line = new byte[ENTRY_BYTES];
        return
        [
            await FlushedPendingIndex(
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
                        LineOfSavedEntity(entity, line, freshBody, offset)
                    );
                    offset += freshBody.Body.Length + 1;
                },
                sequence,
                head.BodiesGeneration
            )
        ];
    }

    private static async Task<IReadOnlyCollection<OneOf<PendingMove, Erasure, Leftover>>> BodyCompactionSteps(
        string directory,
        string entity,
        Stream oldIndex,
        IndexHead head,
        IReadOnlyList<IndexChange> changes,
        long sequence,
        Readers waiting
    )
    {
        var pendingPath = UniquePendingPath(directory, entity);
        try
        {
            PendingMove move;
            await using (var copy = new FileStream(pendingPath, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                // This file always exists here, for only a file that has grown too large is compacted.
                using var held = FileOpenToAppenders(
                    BodiesPath(directory, entity, head.BodiesGeneration)
                );
                var run = new StoredRun(0, 0, 0, 0);
                var offset = 0L;
                var relocatedLines = new byte[ENTRY_BYTES * MAX_BLOCK_LINES];
                var room = new byte[CHUNK_BYTES];
                move = await FlushedPendingIndex(
                    directory,
                    entity,
                    oldIndex,
                    head,
                    changes,
                    async (index, lines) =>
                    {
                        foreach (var line in Enumerable.Range(0, lines.Length / ENTRY_BYTES))
                        {
                            var stored = BodyOffset(
                                entity,
                                lines.Span.Slice(ENTRY_BYTES * line, ENTRY_BYTES)
                            );
                            var length = BodyLength(
                                entity,
                                lines.Span.Slice(ENTRY_BYTES * line, ENTRY_BYTES)
                            ) + 1;
                            if (!FitsBehindRun(run, stored, length))
                            {
                                await CopyRun(entity, copy, held, run, room);
                                run = new StoredRun(stored, 0, 0, 0);
                            }
                            run = ExtendedByBody(run, length);
                            CopyLineWithOffset(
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
                        await CopyRun(entity, copy, held, run, room);
                        run = new StoredRun(0, 0, 0, 0);
                        await AppendLine(copy, freshBody.Body);
                        await index.WriteAsync(
                            LineOfSavedEntity(entity, relocatedLines, freshBody, offset)
                        );
                        offset += freshBody.Body.Length + 1;
                    },
                    sequence,
                    sequence
                );
                await CopyRun(entity, copy, held, run, room);
                copy.Flush(flushToDisk: true);
            }
            // Readers of the old state still need the old file, so it is deleted once they have finished.
            return
            [
                new PendingMove(
                    pendingPath,
                    BodiesPath(directory, entity, sequence)
                ),
                move,
                new Leftover(
                    BodiesPath(directory, entity, head.BodiesGeneration),
                    waiting
                )
            ];
        }
        catch
        {
            DeleteIfAllowed(pendingPath);
            throw;
        }
    }

    private static async Task CopyRun(string entity, Stream copy, SafeFileHandle held, StoredRun run, byte[] room)
    {
        var runBytes = BufferOfLength(room, run.Length);
        await FillFromOffset(entity, held, run.Offset, runBytes);
        await copy.WriteAsync(runBytes);
    }

    private static void CopyLineWithOffset(string entity, ReadOnlySpan<byte> line, Span<byte> into, long offset)
    {
        line.CopyTo(into);
        FillWithText(
            entity,
            into.Slice(OFFSET_START, LONG_DIGITS),
            $"{offset:D19}"
        );
    }

    private static ReadOnlyMemory<byte> LineOfSavedEntity(string entity, byte[] into, FreshBody freshBody, long offset)
    {
        FillWithText(
            entity,
            into.AsSpan(0, ENTRY_BYTES),
            $"{freshBody.Id:N} {freshBody.Version:N} {offset:D19} {freshBody.Body.Length:D10}\n"
        );
        return into.AsMemory(0, ENTRY_BYTES);
    }

    private static async Task<PendingMove> FlushedPendingIndex(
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
        var pendingPath = UniquePendingPath(directory, entity);
        try
        {
            await using var index = new FileStream(pendingPath, FileMode.Create, FileAccess.Write, FileShare.None, CHUNK_BYTES);
            var count = head.Count;
            var live = head.Live;
            index.Seek(HEAD_BYTES, SeekOrigin.Begin);
            await WalkIndexWithChanges(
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
                    live -= BodyLength(entity, line.Span) + 1;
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
            DeleteIfAllowed(pendingPath);
            throw;
        }
    }

    private static string UniquePendingPath(string directory, string entity) => Path.Combine(directory, $"{entity}.{Guid.NewGuid():N}.pending");

    private static void FillWithText(string entity, Span<byte> into, [InterpolatedStringHandlerArgument(nameof(into))] ref Utf8.TryWriteInterpolatedStringHandler text)
    {
        if (!Utf8.TryWrite(into, ref text, out var writtenBytes) || writtenBytes != into.Length)
            throw new InvalidOperationException(
                $"A line of the index of {entity} came out at {writtenBytes} bytes where it takes {into.Length}."
            );
    }

    private static async Task AppendLine(Stream file, byte[] body)
    {
        await file.WriteAsync(body);
        file.WriteByte((byte)'\n');
    }

    private static void DeleteIfAllowed(string target)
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

    /// <summary>Bytes of a saved entity, with its id and version.</summary>
    private sealed record FreshBody(Guid Id, Guid Version, byte[] Body);

    /// <summary>Changed id as digits, with the saved entity, or None if removed.</summary>
    private sealed record IndexChange(byte[] Id, OneOf<FreshBody, None> Entry);

    /// <summary>Place of one entity in the file, with its id and version.</summary>
    private sealed record BodyPlace(Guid Id, Guid Version, long Offset, int Length);

    /// <summary>Neighbouring bytes of the file, and the places they cover.</summary>
    private readonly record struct StoredRun(long Offset, int Length, int First, int Count);

    /// <summary>Head of an index: count and bytes of its entities, generations of index and entity file.</summary>
    private sealed record IndexHead(long Count, long Live, long Generation, long BodiesGeneration);
}
