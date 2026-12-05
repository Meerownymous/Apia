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
    // The head line: a ten-digit count (an int's widest), a 19-digit count of live bytes (a long's widest),
    // a space and a newline.
    private const int Head = 10 + 1 + 19 + 1;
    // An index line: id, version, a 19-digit offset (a long's widest), a 10-digit length, three spaces and a newline.
    private const int Entry = 32 + 1 + 32 + 1 + 19 + 1 + 10 + 1;
    // An index line up to its offset: id, version and the two spaces after them.
    private const int Named = 32 + 1 + 32 + 1;
    // The most bytes of adjoining entities a read or a compaction moves at once.
    private const int Chunk = 1 << 20;

    private readonly string index = Path.Combine(directory, $"{typeof(T).Name}.index");
    private readonly string bodies = Path.Combine(directory, $"{typeof(T).Name}.bodies");
    private readonly string singleFile = Path.Combine(directory, $"{typeof(T).Name}.entities");
    private readonly string singleDocument = Path.Combine(directory, $"{typeof(T).Name}.json");

    public async Task<OneOf<Versioned<T>, NotFound>> Entity(Guid id)
    {
        if (Absent())
            return new NotFound();
        await using var stream = Opened(index);
        return (await Places(stream, new[] { id })).TryGetValue(id, out var place)
            ? OneOf<Versioned<T>, NotFound>.FromT0(new Versioned<T>(json.Entity(await Body(place)), place.Version))
            : new NotFound();
    }

    public async Task<IReadOnlyDictionary<Guid, Guid>> Versions(IReadOnlyCollection<Guid> ids)
    {
        if (Absent())
            return new Dictionary<Guid, Guid>();
        await using var stream = Opened(index);
        return (await Places(stream, ids))
            .ToDictionary(place => place.Key, place => place.Value.Version);
    }

    public async Task<IReadOnlyDictionary<Guid, Versioned<T>>> Entities()
    {
        if (Absent())
            return new Dictionary<Guid, Versioned<T>>();
        await using var stream = Opened(index);
        var places = Indexed(await Lines(stream, (await Counted(stream)).Count)).ToList();
        using var held = Handle(bodies);
        var entities = new Dictionary<Guid, Versioned<T>>(places.Count);
        // Bytes appended beside this read lie past every place the index names, so no run reaches them.
        foreach (var run in Runs(places))
            foreach (var (place, body) in Sliced(places, run, await Bytes(held, run.Offset, run.Length)))
                entities.Add(place.Id, new Versioned<T>(json.Entity(body), place.Version));
        return entities;
    }

    public async Task<IReadOnlyCollection<OneOf<PendingMove, Erasure>>> Written(
        IReadOnlyDictionary<Guid, Versioned<T>> saved,
        IReadOnlyCollection<Guid> removed)
    {
        // Every saved entity is serialised before the first byte reaches the disk, so one that cannot be
        // leaves the type's files as they were.
        var changes = Changes(saved, removed);
        Directory.CreateDirectory(directory);
        var (counted, lines) = Absent() ? (new IndexHead(0, 0), Array.Empty<byte>()) : await Indexed(index);
        var merged = Merged(lines, changes);
        var live = Live(counted.Live, lines, changes);
        // Rewrites leave the bytes they replaced behind; once those outweigh the live entities, the bodies
        // are copied afresh, byte for byte, which keeps the cost of a change constant on average.
        return (System.IO.File.Exists(bodies) ? new FileInfo(bodies).Length : 0)
               + Fresh(merged).Sum(fresh => fresh.Body.Length + 1L) > 2 * live
            ? await Compacted(lines, merged, live)
            : await Appended(lines, merged, live, changes);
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
                + $"{Path.GetFileName(index)} and appends entities to {Path.GetFileName(bodies)}, so that a "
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
        => new(path, FileMode.Open, FileAccess.Read, FileShare.Read);

    /// <summary>Bodies opened for reading beside the commit that appends to them.</summary>
    private static SafeFileHandle Handle(string path)
        => System.IO.File.OpenHandle(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);

    /// <summary>The head of the index and every line below it, read in one go.</summary>
    private static async Task<(IndexHead Head, byte[] Lines)> Indexed(string path)
    {
        await using var stream = Opened(path);
        var counted = await Counted(stream);
        return (counted, await Lines(stream, counted.Count));
    }

    /// <summary>The head of the index as its first line says.</summary>
    private static async Task<IndexHead> Counted(Stream file)
    {
        var head = new byte[Head];
        file.Seek(0, SeekOrigin.Begin);
        await file.ReadExactlyAsync(head);
        return new IndexHead(
            int.Parse(Encoding.ASCII.GetString(head, 0, 10)),
            long.Parse(Encoding.ASCII.GetString(head, 11, 19)));
    }

    /// <summary>Where each of these ids lies, for the ids the index names.</summary>
    private static async Task<IReadOnlyDictionary<Guid, EntityPlace>> Places(
        Stream file,
        IReadOnlyCollection<Guid> ids)
    {
        var count = (await Counted(file)).Count;
        var places = new Dictionary<Guid, EntityPlace>();
        foreach (var id in ids.Distinct())
            (await Halved(file, count, id)).Switch(place => places.Add(id, place), _ => { });
        return places;
    }

    /// <summary>Where the index says this id lies, found by binary search, or <see cref="NotFound"/>.</summary>
    private static async Task<OneOf<EntityPlace, NotFound>> Halved(Stream file, int count, Guid id)
    {
        var wanted = id.ToString("N");
        var line = new byte[Entry];
        var first = 0;
        var last = count - 1;
        while (first <= last)
        {
            var middle = (first + last) / 2;
            file.Seek(Head + (long)Entry * middle, SeekOrigin.Begin);
            await file.ReadExactlyAsync(line);
            var against = string.CompareOrdinal(Encoding.ASCII.GetString(line, 0, 32), wanted);
            if (against == 0)
                return Place(line, 0);
            if (against < 0)
                first = middle + 1;
            else
                last = middle - 1;
        }
        return new NotFound();
    }

    /// <summary>The whole index below its head, read in one go.</summary>
    private static async Task<byte[]> Lines(Stream file, int count)
    {
        var lines = new byte[Entry * count];
        file.Seek(Head, SeekOrigin.Begin);
        await file.ReadExactlyAsync(lines);
        return lines;
    }

    /// <summary>The place each index line names, in index order.</summary>
    private static IEnumerable<EntityPlace> Indexed(byte[] lines)
        => Enumerable.Range(0, lines.Length / Entry).Select(line => Place(lines, line));

    /// <summary>The place the index line with this number names.</summary>
    private static EntityPlace Place(byte[] lines, int line)
        => new(
            Guid.ParseExact(Encoding.ASCII.GetString(lines, line * Entry, 32), "N"),
            Guid.ParseExact(Encoding.ASCII.GetString(lines, line * Entry + 33, 32), "N"),
            Offset(lines, line),
            Length(lines, line));

    /// <summary>Where the bytes of the entity on this index line start.</summary>
    private static long Offset(byte[] lines, int line)
        => long.Parse(Encoding.ASCII.GetString(lines, line * Entry + Named, 19));

    /// <summary>How many bytes the entity on this index line takes.</summary>
    private static int Length(byte[] lines, int line)
        => int.Parse(Encoding.ASCII.GetString(lines, line * Entry + Named + 20, 10));

    /// <summary>The bytes of the entity lying here, read from the type's bodies.</summary>
    private async Task<byte[]> Body(EntityPlace place)
    {
        using var held = Handle(bodies);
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

    /// <summary>
    /// The entries of the changed index in order: the number of an old line kept as it stands, or the bytes of
    /// a saved entity.
    /// </summary>
    private static IReadOnlyList<OneOf<int, FreshBody>> Merged(byte[] lines, IReadOnlyList<IndexChange> changes)
    {
        var merged = new List<OneOf<int, FreshBody>>(lines.Length / Entry + changes.Count);
        foreach (var step in Walked(lines, changes))
            if (step.Against < 0)
                merged.Add(step.Line);
            else
                changes[step.Change].Entry.Switch(fresh => merged.Add(fresh), _ => { });
        return merged;
    }

    /// <summary>The bytes the live entities take once these changes replace the lines that name their ids.</summary>
    private static long Live(long stored, byte[] lines, IReadOnlyList<IndexChange> changes)
        => stored
           - Walked(lines, changes).Where(step => step.Against == 0).Sum(step => Length(lines, step.Line) + 1L)
           + changes.Sum(change => change.Entry.Match(fresh => fresh.Body.Length + 1L, _ => 0L));

    /// <summary>
    /// The old index lines and the changes walked together in index order; a step names the side that comes
    /// first, or both where they name one id.
    /// </summary>
    private static IEnumerable<IndexStep> Walked(byte[] lines, IReadOnlyList<IndexChange> changes)
    {
        var line = 0;
        var change = 0;
        while (line < lines.Length / Entry || change < changes.Count)
        {
            var against = Order(lines, line, changes, change);
            yield return new IndexStep(line, change, against);
            line += against <= 0 ? 1 : 0;
            change += against >= 0 ? 1 : 0;
        }
    }

    /// <summary>
    /// How the old line and the change compare in index order: below zero where the line comes first, above
    /// zero where the change does, zero where both name one id; a side that has run out comes last.
    /// </summary>
    private static int Order(byte[] lines, int line, IReadOnlyList<IndexChange> changes, int change)
    {
        if (line >= lines.Length / Entry)
            return 1;
        if (change >= changes.Count)
            return -1;
        return lines.AsSpan(line * Entry, 32).SequenceCompareTo(changes[change].Id);
    }

    /// <summary>The saved entities among the entries, in index order.</summary>
    private static IEnumerable<FreshBody> Fresh(IEnumerable<OneOf<int, FreshBody>> merged)
        => merged.SelectMany(entry => entry.Match(_ => Array.Empty<FreshBody>(), fresh => new[] { fresh }));

    /// <summary>
    /// The saved entities appended to the bodies where they stand, behind every byte a read of the old index
    /// reaches, the index naming them left pending, and the bytes of every entity they replace or remove to be
    /// erased once that index is out.
    /// </summary>
    private async Task<IReadOnlyCollection<OneOf<PendingMove, Erasure>>> Appended(
        byte[] lines,
        IReadOnlyList<OneOf<int, FreshBody>> merged,
        long live,
        IReadOnlyList<IndexChange> changes)
    {
        long end;
        await using (var appended = new FileStream(bodies, FileMode.OpenOrCreate, FileAccess.Write, FileShare.Read))
        {
            end = appended.Seek(0, SeekOrigin.End);
            foreach (var fresh in Fresh(merged))
                await Append(appended, fresh.Body);
            appended.Flush(flushToDisk: true);
        }
        return [await Pending(index, merged.Count, live, AppendedLines(lines, merged, end)), .. Spent(lines, changes)];
    }

    /// <summary>The bytes of every entity these changes replace or remove, newlines left standing.</summary>
    private IEnumerable<Erasure> Spent(byte[] lines, IReadOnlyList<IndexChange> changes)
        => Walked(lines, changes)
            .Where(step => step.Against == 0)
            .Select(step => new Erasure(bodies, Offset(lines, step.Line), Length(lines, step.Line)));

    /// <summary>The index lines once the saved entities lie in order from this offset on.</summary>
    private static byte[] AppendedLines(byte[] lines, IReadOnlyList<OneOf<int, FreshBody>> merged, long end)
    {
        var appended = new byte[merged.Count * Entry];
        var offset = end;
        foreach (var (entry, position) in merged.Select((entry, position) => (entry, position)))
            entry.Switch(
                line => Buffer.BlockCopy(lines, line * Entry, appended, position * Entry, Entry),
                fresh =>
                {
                    Spell(appended.AsSpan(position * Entry, Entry), fresh.Id, fresh.Version, offset, fresh.Body.Length);
                    offset += fresh.Body.Length + 1;
                });
        return appended;
    }

    /// <summary>
    /// Bodies holding the live entities alone, the kept ones copied byte for byte, and the index naming them,
    /// both left pending.
    /// </summary>
    private async Task<IReadOnlyCollection<OneOf<PendingMove, Erasure>>> Compacted(
        byte[] lines,
        IReadOnlyList<OneOf<int, FreshBody>> merged,
        long live)
    {
        var pending = PendingPath();
        try
        {
            await using (var copy = new FileStream(pending, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                // Only a type holding bodies is compacted: a first commit lies within twice its own bytes.
                using var held = Handle(bodies);
                foreach (var piece in Pieces(lines, merged))
                    await copy.WriteAsync(await piece.Match(run => Bytes(held, run.Offset, run.Length), Task.FromResult));
                copy.Flush(flushToDisk: true);
            }
            return [new PendingMove(pending, bodies), await Pending(index, merged.Count, live, RelocatedLines(lines, merged))];
        }
        catch
        {
            Discard(pending);
            throw;
        }
    }

    /// <summary>
    /// What a compaction writes, in order: runs of kept bytes to copy, each as long as adjoining entities and a
    /// chunk allow, and saved entities as lines of their own.
    /// </summary>
    private static IReadOnlyList<OneOf<StoredRun, byte[]>> Pieces(byte[] lines, IEnumerable<OneOf<int, FreshBody>> merged)
    {
        var pieces = new List<OneOf<StoredRun, byte[]>>();
        foreach (var entry in merged)
            entry.Switch(
                line => Gather(pieces, Offset(lines, line), Length(lines, line) + 1),
                fresh => pieces.Add(fresh.Body.Append((byte)'\n').ToArray()));
        return pieces;
    }

    /// <summary>Adds these kept bytes to the run they adjoin, or starts a run of their own.</summary>
    private static void Gather(List<OneOf<StoredRun, byte[]>> pieces, long offset, int length)
    {
        if (pieces.Count > 0 && pieces[^1].Match(run => Adjoins(run, offset, length), _ => false))
            pieces[^1] = pieces[^1].Match(run => Extended(run, length), _ => new StoredRun(offset, length, 0, 1));
        else
            pieces.Add(new StoredRun(offset, length, 0, 1));
    }

    /// <summary>The index lines once every entry's bytes lie one after another from the start of the bodies.</summary>
    private static byte[] RelocatedLines(byte[] lines, IReadOnlyList<OneOf<int, FreshBody>> merged)
    {
        var relocated = new byte[merged.Count * Entry];
        var offset = 0L;
        foreach (var (entry, position) in merged.Select((entry, position) => (entry, position)))
            offset += entry.Match(
                line =>
                {
                    Buffer.BlockCopy(lines, line * Entry, relocated, position * Entry, Entry);
                    Spell(relocated.AsSpan(position * Entry + Named, 19), $"{offset:D19}");
                    return Length(lines, line) + 1L;
                },
                fresh =>
                {
                    Spell(relocated.AsSpan(position * Entry, Entry), fresh.Id, fresh.Version, offset, fresh.Body.Length);
                    return fresh.Body.Length + 1L;
                });
        return relocated;
    }

    /// <summary>An index under its head, written beside its target and left pending.</summary>
    private async Task<PendingMove> Pending(string target, int count, long live, byte[] lines)
    {
        var pending = PendingPath();
        try
        {
            await using var stream = new FileStream(pending, FileMode.Create, FileAccess.Write, FileShare.None);
            await stream.WriteAsync(Encoding.ASCII.GetBytes($"{count:D10} {live:D19}\n"));
            await stream.WriteAsync(lines);
            stream.Flush(flushToDisk: true);
            return new PendingMove(pending, target);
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

    /// <summary>One step of walking an index and its changes together, and which side comes first.</summary>
    private readonly record struct IndexStep(int Line, int Change, int Against);

    /// <summary>How many entities an index names, and how many bytes their bodies take, newlines included.</summary>
    private sealed record IndexHead(int Count, long Live);
}
