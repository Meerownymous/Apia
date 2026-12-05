using System.Text;
using System.Runtime.CompilerServices;
using System.Text.Unicode;
using Microsoft.Win32.SafeHandles;
using OneOf;
using Apia;
using Apia.Memory.Store;

namespace Apia.File;

/// <summary>
/// An entity type's file that answers a read of one id in the same short time however many entities it holds,
/// and that a commit changes by what it changed; a directory in the format of an earlier version throws
/// InvalidOperationException.
/// </summary>
public sealed class IndexedEntityFile<T>(string directory, IEntityJson<T> json)
    : IEntityFile<T>
{
    // The head line: the count of entities, the bytes their bodies take, the generation of this state and the
    // generation of the bodies it names, each with a long's widest 19 digits, three spaces and a newline.
    private const int Head = 4 * 19 + 4;
    // An index line: id, version, a 19-digit offset (a long's widest), a 10-digit length, three spaces and a newline.
    private const int Entry = 32 + 1 + 32 + 1 + 19 + 1 + 10 + 1;
    // An index line up to its offset: id, version and the two spaces after them.
    private const int Named = 32 + 1 + 32 + 1;
    // The most bytes of adjoining entities a read or a compaction moves at once.
    private const int Chunk = 1 << 20;
    // The most index lines a read or a commit holds at once.
    private const int Block = 4096;

    private readonly string index = Path.Combine(directory, $"{typeof(T).Name}.index");
    private readonly string singleFile = Path.Combine(directory, $"{typeof(T).Name}.entities");
    private readonly string singleDocument = Path.Combine(directory, $"{typeof(T).Name}.json");

    public async Task<OneOf<Versioned<T>, NotFound>> Entity(Guid id)
    {
        if (Absent())
            return new NotFound();
        await using var stream = Opened(index);
        var head = await Counted(stream);
        return (await Places(stream, head.Count, new[] { id })).TryGetValue(id, out var place)
            ? OneOf<Versioned<T>, NotFound>.FromT0(new Versioned<T>(json.Entity(await Body(place, head)), place.Version))
            : new NotFound();
    }

    public async Task<IReadOnlyDictionary<Guid, Guid>> Versions(IReadOnlyCollection<Guid> ids)
    {
        if (Absent())
            return new Dictionary<Guid, Guid>();
        await using var stream = Opened(index);
        return (await Places(stream, (await Counted(stream)).Count, ids))
            .ToDictionary(place => place.Key, place => place.Value.Version);
    }

    public async Task<IAsyncEnumerable<Versioned<T>>> Entities()
    {
        if (Absent())
            return AsyncEnumerable.Empty<Versioned<T>>();
        var stream = Opened(index);
        try
        {
            var head = await Counted(stream);
            // The mark tells a publication that this state is still read; its bodies stay as they are until
            // the mark is let go.
            var mark = new FileStream(Mark(head.Generation), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.ReadWrite | FileShare.Delete);
            return Streamed(stream, head, mark, Handle(Bodies(head.Bodies)));
        }
        catch
        {
            await stream.DisposeAsync();
            throw;
        }
    }

    public async Task<IReadOnlyCollection<OneOf<PendingMove, Erasure, Leftover>>> Written(
        IReadOnlyDictionary<Guid, Versioned<T>> saved,
        IReadOnlyCollection<Guid> removed)
    {
        // Every saved entity is serialised before the first byte reaches the disk, so one that cannot be
        // leaves the type's files as they were.
        var changes = Changes(saved, removed);
        Directory.CreateDirectory(directory);
        if (Absent())
            return await Appended(Stream.Null, new IndexHead(0, 0, 0, 1), changes);
        await using var old = Opened(index);
        var head = await Counted(old);
        // Rewrites leave the bytes they replaced behind; once those outweigh the live entities, the bodies
        // are copied afresh, byte for byte, which keeps the cost of a change constant on average.
        return (System.IO.File.Exists(Bodies(head.Bodies)) ? new FileInfo(Bodies(head.Bodies)).Length : 0) > 2 * head.Live
            ? await Compacted(old, head, changes)
            : await Appended(old, head, changes);
    }

    /// <summary>Whether the type has no index here yet; files in an earlier backend's format throw.</summary>
    private bool Absent()
    {
        if (System.IO.File.Exists(index))
            return false;
        if (System.IO.File.Exists(singleFile))
            throw new InvalidOperationException(
                $"{singleFile} holds the whole of {typeof(T).Name}, index and entities, in one file, which is how "
                + "an earlier version of this backend stored an entity type. This one keeps the index in "
                + $"{Path.GetFileName(index)} and appends entities to {typeof(T).Name}.<generation>.bodies, so that a "
                + "commit writes only what it changed, and it leaves a file it cannot read where it stands.");
        if (System.IO.File.Exists(singleDocument))
            throw new InvalidOperationException(
                $"{singleDocument} holds the whole of {typeof(T).Name} in one JSON document, which is how an "
                + "earlier version of this backend stored an entity type. This one keeps an index in "
                + $"{Path.GetFileName(index)}, so that a read of one entity reads that entity's own bytes, "
                + "and it leaves a document it cannot read where it stands.");
        return true;
    }

    /// <summary>An index opened for reading; a commit replaces it whole and never writes into it.</summary>
    private static FileStream Opened(string path)
        => new(path, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete);

    /// <summary>Bodies opened for reading beside the commit that appends to them.</summary>
    private static SafeFileHandle Handle(string path)
        => System.IO.File.OpenHandle(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);

    /// <summary>The bodies of this generation.</summary>
    private string Bodies(long generation) => Path.Combine(directory, $"{typeof(T).Name}.{generation}.bodies");

    /// <summary>The mark the readers of this generation's state hold open.</summary>
    private string Mark(long generation) => Path.Combine(directory, $"{typeof(T).Name}.{generation}.reading");

    /// <summary>The readers of this generation's state and the ones before it.</summary>
    private static Readers Readers(IndexHead head) => new(typeof(T).Name, head.Generation);

    /// <summary>
    /// Every entity of a state, read from these files front to back, which it lets go of, mark and all, at the
    /// end of the stream.
    /// </summary>
    private async IAsyncEnumerable<Versioned<T>> Streamed(Stream stream, IndexHead head, Stream mark, SafeFileHandle held)
    {
        try
        {
            await foreach (var block in Blocks(stream, head.Count))
            {
                var places = Indexed(block);
                foreach (var run in Runs(places))
                    foreach (var (place, body) in Sliced(places, run, await Bytes(held, run.Offset, run.Length)))
                        yield return new Versioned<T>(json.Entity(body), place.Version);
            }
        }
        finally
        {
            held.Dispose();
            await mark.DisposeAsync();
            await stream.DisposeAsync();
        }
    }

    /// <summary>The head of the index as its first line says.</summary>
    private static async Task<IndexHead> Counted(Stream file)
    {
        var head = new byte[Head];
        file.Seek(0, SeekOrigin.Begin);
        await file.ReadExactlyAsync(head);
        return new IndexHead(
            long.Parse(Encoding.ASCII.GetString(head, 0, 19)),
            long.Parse(Encoding.ASCII.GetString(head, 20, 19)),
            long.Parse(Encoding.ASCII.GetString(head, 40, 19)),
            long.Parse(Encoding.ASCII.GetString(head, 60, 19)));
    }

    /// <summary>Where each of these ids lies, for the ids the index names.</summary>
    private static async Task<IReadOnlyDictionary<Guid, EntityPlace>> Places(
        Stream file,
        long count,
        IReadOnlyCollection<Guid> ids)
    {
        var places = new Dictionary<Guid, EntityPlace>();
        foreach (var id in ids.Distinct())
            (await Halved(file, count, id)).Switch(place => places.Add(id, place), _ => { });
        return places;
    }

    /// <summary>Where the index says this id lies, found by binary search, or <see cref="NotFound"/>.</summary>
    private static async Task<OneOf<EntityPlace, NotFound>> Halved(Stream file, long count, Guid id)
    {
        var wanted = id.ToString("N");
        var line = new byte[Entry];
        var first = 0L;
        var last = count - 1;
        while (first <= last)
        {
            var middle = (first + last) / 2;
            file.Seek(Head + Entry * middle, SeekOrigin.Begin);
            await file.ReadExactlyAsync(line);
            var against = string.CompareOrdinal(Encoding.ASCII.GetString(line, 0, 32), wanted);
            if (against == 0)
                return Place(line);
            if (against < 0)
                first = middle + 1;
            else
                last = middle - 1;
        }
        return new NotFound();
    }

    /// <summary>
    /// The lines below the head, front to back, a block at a time; each block lives until the next is read.
    /// </summary>
    private static async IAsyncEnumerable<ReadOnlyMemory<byte>> Blocks(Stream file, long count)
    {
        var block = new byte[Entry * Math.Min(count, Block)];
        file.Seek(Head, SeekOrigin.Begin);
        for (var left = count; left > 0; left -= Block)
        {
            var taken = block.AsMemory(0, Entry * (int)Math.Min(left, Block));
            await file.ReadExactlyAsync(taken);
            yield return taken;
        }
    }

    /// <summary>The place each line of this block names, in index order.</summary>
    private static IReadOnlyList<EntityPlace> Indexed(ReadOnlyMemory<byte> block)
        => Enumerable.Range(0, block.Length / Entry)
            .Select(line => Place(block.Span.Slice(Entry * line, Entry)))
            .ToList();

    /// <summary>The place an index line names.</summary>
    private static EntityPlace Place(ReadOnlySpan<byte> line)
        => new(
            Guid.ParseExact(Encoding.ASCII.GetString(line[..32]), "N"),
            Guid.ParseExact(Encoding.ASCII.GetString(line.Slice(33, 32)), "N"),
            Offset(line),
            Length(line));

    /// <summary>Where the bytes of the entity on this index line start.</summary>
    private static long Offset(ReadOnlySpan<byte> line)
        => long.Parse(Encoding.ASCII.GetString(line.Slice(Named, 19)));

    /// <summary>How many bytes the entity on this index line takes.</summary>
    private static int Length(ReadOnlySpan<byte> line)
        => int.Parse(Encoding.ASCII.GetString(line.Slice(Named + 20, 10)));

    /// <summary>The bytes of the entity lying here, read from the bodies this state names.</summary>
    private async Task<byte[]> Body(EntityPlace place, IndexHead head)
    {
        using var held = Handle(Bodies(head.Bodies));
        return await Bytes(held, place.Offset, place.Length);
    }

    /// <summary>The bytes lying here.</summary>
    private static async Task<byte[]> Bytes(SafeFileHandle file, long offset, int length)
    {
        var bytes = new byte[length];
        var read = 0;
        while (read < length)
            read += await Brought(file, bytes.AsMemory(read), offset + read);
        return bytes;
    }

    /// <summary>How many bytes one read brought; a file that ends before them throws.</summary>
    private static async Task<int> Brought(SafeFileHandle file, Memory<byte> into, long offset)
    {
        var read = await RandomAccess.ReadAsync(file, into, offset);
        return read > 0
            ? read
            : throw new EndOfStreamException($"The bodies of {typeof(T).Name} end before the bytes their index names.");
    }

    /// <summary>
    /// The places in index order gathered into runs of adjoining bytes, each one read at a time and none
    /// longer than a chunk unless a single entity is.
    /// </summary>
    private static IReadOnlyList<StoredRun> Runs(IReadOnlyList<EntityPlace> places)
    {
        var runs = new List<StoredRun>();
        foreach (var (place, at) in places.Select((place, at) => (place, at)))
            if (runs.Count > 0 && Adjoins(runs[^1], place.Offset, place.Length + 1))
                runs[^1] = Extended(runs[^1], place.Length + 1);
            else
                runs.Add(new StoredRun(place.Offset, place.Length + 1, at, 1));
        return runs;
    }

    /// <summary>The bytes of each place of this run, cut from the bytes the run read.</summary>
    private static IEnumerable<(EntityPlace Place, byte[] Body)> Sliced(
        IReadOnlyList<EntityPlace> places,
        StoredRun run,
        byte[] read)
        => places
            .Skip(run.First)
            .Take(run.Count)
            .Select(place => (place, read.AsSpan((int)(place.Offset - run.Offset), place.Length).ToArray()));

    /// <summary>Whether these bytes start where the run ends and still fit into its chunk.</summary>
    private static bool Adjoins(StoredRun run, long offset, int length)
        => run.Offset + run.Length == offset && run.Length + length <= Chunk;

    /// <summary>The run reaching over one more entity's bytes.</summary>
    private static StoredRun Extended(StoredRun run, int length)
        => run with { Length = run.Length + length, Count = run.Count + 1 };

    /// <summary>Every changed id in index order, with the bytes of its saved entity or as removed.</summary>
    private IReadOnlyList<IndexChange> Changes(
        IReadOnlyDictionary<Guid, Versioned<T>> saved,
        IReadOnlyCollection<Guid> removed)
    {
        var changes = new Dictionary<Guid, OneOf<FreshBody, Removal>>();
        foreach (var (id, entity) in saved)
            changes[id] = new FreshBody(id, entity.Version, json.Body(entity.Entity));
        foreach (var id in removed)
            changes[id] = new Removal();
        return changes
            .Select(change => (Id: change.Key.ToString("N"), Entry: change.Value))
            .OrderBy(change => change.Id, StringComparer.Ordinal)
            .Select(change => new IndexChange(Encoding.ASCII.GetBytes(change.Id), change.Entry))
            .ToList();
    }

    /// <summary>The saved entities among the changes, in index order.</summary>
    private static IEnumerable<FreshBody> Fresh(IEnumerable<IndexChange> changes)
        => changes.SelectMany(change => change.Entry.Match(fresh => new[] { fresh }, _ => Array.Empty<FreshBody>()));

    /// <summary>
    /// Walks the old index and the changes together in index order, a block of lines at a time: each run of
    /// lines no change names goes to kept, each saved entity to fresh, and each line a change names to
    /// replaced. A kept run lives until the walk goes on.
    /// </summary>
    private static async Task Walk(
        Stream old,
        long count,
        IReadOnlyList<IndexChange> changes,
        Func<ReadOnlyMemory<byte>, Task> kept,
        Func<FreshBody, Task> fresh,
        Action<ReadOnlyMemory<byte>> replaced)
    {
        var change = 0;
        await foreach (var block in Blocks(old, count))
        {
            var lines = block.Length / Entry;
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
                await Kept(block, start, line, kept);
                if (against == 0)
                    replaced(block.Slice(Entry * line++, Entry));
                await Emitted(changes[change++], fresh);
                start = line;
            }
            await Kept(block, start, lines, kept);
        }
        while (change < changes.Count)
            await Emitted(changes[change++], fresh);
    }

    /// <summary>
    /// How the line and the change compare in index order: below zero where the line comes first or the
    /// changes have run out, above zero where the change does, zero where both name one id.
    /// </summary>
    private static int Order(ReadOnlyMemory<byte> block, int line, IReadOnlyList<IndexChange> changes, int change)
        => change < changes.Count ? block.Span.Slice(Entry * line, 32).SequenceCompareTo(changes[change].Id) : -1;

    /// <summary>Hands the lines from start up to end to kept, where there are any.</summary>
    private static Task Kept(ReadOnlyMemory<byte> block, int start, int end, Func<ReadOnlyMemory<byte>, Task> kept)
        => end > start ? kept(block.Slice(Entry * start, Entry * (end - start))) : Task.CompletedTask;

    /// <summary>Hands a saved entity to fresh; a removal hands on nothing.</summary>
    private static Task Emitted(IndexChange change, Func<FreshBody, Task> fresh)
        => change.Entry.Match(fresh, _ => Task.CompletedTask);

    /// <summary>
    /// The saved entities appended to the bodies where they stand, behind every byte a read of the old index
    /// reaches, the index naming them left pending, and the bytes of every entity they replace or remove to be
    /// erased once that index is out.
    /// </summary>
    private async Task<IReadOnlyCollection<OneOf<PendingMove, Erasure, Leftover>>> Appended(
        Stream old,
        IndexHead head,
        IReadOnlyList<IndexChange> changes)
    {
        long offset;
        await using (var appended = new FileStream(Bodies(head.Bodies), FileMode.OpenOrCreate, FileAccess.Write, FileShare.Read | FileShare.Delete))
        {
            offset = appended.Seek(0, SeekOrigin.End);
            foreach (var fresh in Fresh(changes))
                await Append(appended, fresh.Body);
            appended.Flush(flushToDisk: true);
        }
        var spent = new List<Erasure>();
        var spelled = new byte[Entry];
        var move = await Pending(
            old,
            head,
            changes,
            (written, lines) => written.WriteAsync(lines).AsTask(),
            async (written, fresh) =>
            {
                await written.WriteAsync(Spelled(spelled, fresh, offset));
                offset += fresh.Body.Length + 1;
            },
            line => spent.Add(new Erasure(Bodies(head.Bodies), Offset(line.Span), Length(line.Span), Readers(head))),
            head.Bodies);
        return [move, .. spent, new Leftover(Mark(head.Generation), Readers(head))];
    }

    /// <summary>
    /// Bodies holding the live entities alone, the kept ones copied byte for byte in runs, and the index naming
    /// them, both left pending.
    /// </summary>
    private async Task<IReadOnlyCollection<OneOf<PendingMove, Erasure, Leftover>>> Compacted(
        Stream old,
        IndexHead head,
        IReadOnlyList<IndexChange> changes)
    {
        var pending = PendingPath();
        try
        {
            PendingMove move;
            await using (var copy = new FileStream(pending, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                // Only a type holding bodies is compacted: a first commit lies within twice its own bytes.
                using var held = Handle(Bodies(head.Bodies));
                var run = new StoredRun(0, 0, 0, 0);
                var offset = 0L;
                var relocated = new byte[Entry * Block];
                move = await Pending(
                    old,
                    head,
                    changes,
                    async (written, lines) =>
                    {
                        foreach (var line in Enumerable.Range(0, lines.Length / Entry))
                        {
                            var place = Place(lines.Span.Slice(Entry * line, Entry));
                            if (!Adjoins(run, place.Offset, place.Length + 1))
                                run = await Copied(copy, held, run, place.Offset);
                            run = Extended(run, place.Length + 1);
                            Relocate(lines.Span.Slice(Entry * line, Entry), relocated.AsSpan(Entry * line, Entry), offset);
                            offset += place.Length + 1;
                        }
                        await written.WriteAsync(relocated.AsMemory(0, lines.Length));
                    },
                    async (written, fresh) =>
                    {
                        run = await Copied(copy, held, run, 0);
                        await Append(copy, fresh.Body);
                        await written.WriteAsync(Spelled(relocated, fresh, offset));
                        offset += fresh.Body.Length + 1;
                    },
                    _ => { },
                    head.Generation + 1);
                await Copied(copy, held, run, 0);
                copy.Flush(flushToDisk: true);
            }
            // The bodies this state replaces stay for its readers, and go once they have finished.
            return
            [
                new PendingMove(pending, Bodies(head.Generation + 1)),
                move,
                new Leftover(Bodies(head.Bodies), Readers(head)),
                new Leftover(Mark(head.Generation), Readers(head))
            ];
        }
        catch
        {
            Discard(pending);
            throw;
        }
    }

    /// <summary>An empty run starting here, once the bytes of this run have gone from the bodies into the copy.</summary>
    private static async Task<StoredRun> Copied(Stream copy, SafeFileHandle held, StoredRun run, long next)
    {
        if (run.Length > 0)
            await copy.WriteAsync(await Bytes(held, run.Offset, run.Length));
        return new StoredRun(next, 0, 0, 0);
    }

    /// <summary>Copies an index line and spells the offset its entity takes in a compacted copy into it.</summary>
    private static void Relocate(ReadOnlySpan<byte> line, Span<byte> into, long offset)
    {
        line.CopyTo(into);
        Spell(into.Slice(Named, 19), $"{offset:D19}");
    }

    /// <summary>The first line of these bytes, spelled to name a saved entity lying at this offset.</summary>
    private static ReadOnlyMemory<byte> Spelled(byte[] into, FreshBody fresh, long offset)
    {
        Spell(into.AsSpan(0, Entry), fresh.Id, fresh.Version, offset, fresh.Body.Length);
        return into.AsMemory(0, Entry);
    }

    /// <summary>
    /// An index written beside its target from a walk over the old one, its head counted on the way and
    /// written last, left pending.
    /// </summary>
    private async Task<PendingMove> Pending(
        Stream old,
        IndexHead head,
        IReadOnlyList<IndexChange> changes,
        Func<Stream, ReadOnlyMemory<byte>, Task> kept,
        Func<Stream, FreshBody, Task> fresh,
        Action<ReadOnlyMemory<byte>> replaced,
        long bodies)
    {
        var pending = PendingPath();
        try
        {
            await using var written = new FileStream(pending, FileMode.Create, FileAccess.Write, FileShare.None, Chunk);
            var count = head.Count;
            var live = head.Live;
            written.Seek(Head, SeekOrigin.Begin);
            await Walk(
                old,
                head.Count,
                changes,
                lines => kept(written, lines),
                async body =>
                {
                    count++;
                    live += body.Body.Length + 1;
                    await fresh(written, body);
                },
                line =>
                {
                    count--;
                    live -= Length(line.Span) + 1;
                    replaced(line);
                });
            written.Seek(0, SeekOrigin.Begin);
            await written.WriteAsync(Encoding.ASCII.GetBytes($"{count:D19} {live:D19} {head.Generation + 1:D19} {bodies:D19}\n"));
            written.Flush(flushToDisk: true);
            return new PendingMove(pending, index);
        }
        catch
        {
            Discard(pending);
            throw;
        }
    }

    /// <summary>A path beside the type's files that no other file takes.</summary>
    private string PendingPath() => Path.Combine(directory, $"{typeof(T).Name}.{Guid.NewGuid():N}.pending");

    /// <summary>Spells the index line naming where an entity's bytes lie into these bytes.</summary>
    private static void Spell(Span<byte> into, Guid id, Guid version, long offset, int length)
        => Spell(into, $"{id:N} {version:N} {offset:D19} {length:D10}\n");

    /// <summary>Spells this text into these bytes, which it fills to the last.</summary>
    private static void Spell(Span<byte> into, [InterpolatedStringHandlerArgument(nameof(into))] ref Utf8.TryWriteInterpolatedStringHandler text)
    {
        if (!Utf8.TryWrite(into, ref text, out var written) || written != into.Length)
            throw new InvalidOperationException(
                $"A line of the index of {typeof(T).Name} came out at {written} bytes where it takes {into.Length}.");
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

    /// <summary>An id a commit removes.</summary>
    private sealed record Removal;

    /// <summary>A changed id as the index spells it, with the bytes of its saved entity or as removed.</summary>
    private sealed record IndexChange(byte[] Id, OneOf<FreshBody, Removal> Entry);

    /// <summary>
    /// Adjoining bytes of the bodies: where they start, how many they are, and which places, by their first
    /// position in index order and their count, they hold.
    /// </summary>
    private readonly record struct StoredRun(long Offset, int Length, int First, int Count);

    /// <summary>
    /// How many entities an index names, how many bytes their bodies take, newlines included, which generation
    /// the state is, and which generation's bodies it names.
    /// </summary>
    private sealed record IndexHead(long Count, long Live, long Generation, long Bodies);
}
