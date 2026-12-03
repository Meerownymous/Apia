using System.Text;
using OneOf;
using Apia;
using Apia.Memory.Store;

namespace Apia.File;

/// <summary>
/// An entity type's file with an index at its head. A line of twelve digits says how many entities it
/// holds; one fixed width line per entity follows, sorted by id, naming the id, the version stored, the
/// offset the entity's own bytes begin at and their count; then comes one entity's JSON per line, in the
/// index's order.
/// <para>
/// Fixed width and sorted is the whole point: a read of one id seeks to the middle line of the index,
/// compares, and halves, so it reads the depth of the halving in lines of ninety-seven bytes and then
/// the one entity's own bytes. Nothing is held between reads, so nothing has to be invalidated when a
/// publication moves a new file over this one.
/// </para>
/// </summary>
public sealed class IndexedEntityFile<T>(string directory, IEntityJson<T> json)
    : IEntityFile<T>
{
    // The count line: ten digits, an int's widest, and a newline.
    private const int Head = 11;
    // An index line: an id, a version, an offset of nineteen digits — a long's widest, so that no offset
    // can ever outgrow its field — a length of ten, three spaces and a newline.
    private const int Entry = 32 + 1 + 32 + 1 + 19 + 1 + 10 + 1;

    private readonly string path = Path.Combine(directory, $"{typeof(T).Name}.entities");
    private readonly string earlier = Path.Combine(directory, $"{typeof(T).Name}.json");

    public async Task<OneOf<Versioned<T>, NotFound>> Entity(Guid id)
    {
        if (Absent())
            return new NotFound();
        await using var stream = System.IO.File.OpenRead(path);
        return (await Places(stream, new[] { id })).TryGetValue(id, out var place)
            ? OneOf<Versioned<T>, NotFound>.FromT0(
                new Versioned<T>(json.Entity(await Body(stream, place)), place.Version))
            : new NotFound();
    }

    public async Task<IReadOnlyDictionary<Guid, Guid>> Versions(IReadOnlyCollection<Guid> ids)
    {
        if (Absent())
            return new Dictionary<Guid, Guid>();
        await using var stream = System.IO.File.OpenRead(path);
        return (await Places(stream, ids))
            .ToDictionary(place => place.Key, place => place.Value.Version);
    }

    public async Task<IReadOnlyDictionary<Guid, Versioned<T>>> Entities()
    {
        if (Absent())
            return new Dictionary<Guid, Versioned<T>>();
        await using var stream = System.IO.File.OpenRead(path);
        var entities = new Dictionary<Guid, Versioned<T>>();
        foreach (var place in Indexed(await Lines(stream, await Counted(stream))))
            entities.Add(place.Id, new Versioned<T>(json.Entity(await Body(stream, place)), place.Version));
        return entities;
    }

    public async Task<PendingMove> Written(IReadOnlyDictionary<Guid, Versioned<T>> entities)
    {
        Directory.CreateDirectory(directory);
        var sorted = entities.OrderBy(stored => stored.Key.ToString("N"), StringComparer.Ordinal).ToList();
        var pending = Path.Combine(directory, $"{typeof(T).Name}.{Guid.NewGuid():N}.pending");
        try
        {
            await Serialized(sorted, sorted.Select(stored => json.Body(stored.Value.Entity)).ToList(), pending);
            return new PendingMove(pending, path);
        }
        catch
        {
            Discard(pending);
            throw;
        }
    }

    /// <summary>
    /// Whether the type has no file here yet, refusing a directory an earlier version of this backend
    /// wrote rather than reading it as empty and writing over it.
    /// </summary>
    private bool Absent()
    {
        if (System.IO.File.Exists(path))
            return false;
        if (System.IO.File.Exists(earlier))
            throw new InvalidOperationException(
                $"{earlier} holds the whole of {typeof(T).Name} in one JSON document, which is how an "
                + "earlier version of this backend stored an entity type. This one keeps an index at the "
                + $"head of {Path.GetFileName(path)}, so that a read of one entity reads that entity's "
                + "own bytes, and it leaves a document it cannot read where it stands.");
        return true;
    }

    /// <summary>How many entities the file holds, as its first line says.</summary>
    private static async Task<int> Counted(Stream file)
    {
        var head = new byte[Head];
        file.Seek(0, SeekOrigin.Begin);
        await file.ReadExactlyAsync(head);
        return int.Parse(Encoding.ASCII.GetString(head, 0, Head - 1));
    }

    /// <summary>Where each of these ids lies, found by halving the index, the ids it does not name left out.</summary>
    private static async Task<IReadOnlyDictionary<Guid, EntityPlace>> Places(
        Stream file,
        IReadOnlyCollection<Guid> ids)
    {
        var count = await Counted(file);
        var places = new Dictionary<Guid, EntityPlace>();
        foreach (var id in ids.Distinct())
            (await Halved(file, count, id)).Switch(place => places.Add(id, place), _ => { });
        return places;
    }

    /// <summary>
    /// Where the index says this id lies, or nothing where it names no such id. The index is sorted by
    /// id and every line is the same width, so the line an id would stand on is found by halving what is
    /// left rather than by reading from the first line on.
    /// </summary>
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
                return Place(Encoding.ASCII.GetString(line));
            if (against < 0)
                first = middle + 1;
            else
                last = middle - 1;
        }
        return new NotFound();
    }

    /// <summary>The whole index as its lines stand, read in one go for a reading of every entity.</summary>
    private static async Task<string> Lines(Stream file, int count)
    {
        var index = new byte[Entry * count];
        file.Seek(Head, SeekOrigin.Begin);
        await file.ReadExactlyAsync(index);
        return Encoding.ASCII.GetString(index);
    }

    private static IEnumerable<EntityPlace> Indexed(string lines)
        => Enumerable.Range(0, lines.Length / Entry)
            .Select(line => Place(lines.Substring(line * Entry, Entry)));

    /// <summary>The place one index line names.</summary>
    private static EntityPlace Place(string line)
        => new(
            Guid.ParseExact(line[..32], "N"),
            Guid.ParseExact(line[33..65], "N"),
            long.Parse(line[66..85]),
            int.Parse(line[86..96]));

    /// <summary>The bytes of the entity lying here.</summary>
    private static async Task<byte[]> Body(Stream file, EntityPlace place)
    {
        var body = new byte[place.Length];
        file.Seek(place.Offset, SeekOrigin.Begin);
        await file.ReadExactlyAsync(body);
        return body;
    }

    private static async Task Serialized(
        IReadOnlyList<KeyValuePair<Guid, Versioned<T>>> sorted,
        IReadOnlyList<byte[]> bodies,
        string target)
    {
        await using var stream = System.IO.File.Open(target, FileMode.Create, FileAccess.Write);
        await stream.WriteAsync(Encoding.ASCII.GetBytes($"{sorted.Count:D10}\n"));
        await stream.WriteAsync(Encoding.ASCII.GetBytes(Index(sorted, bodies)));
        foreach (var body in bodies)
        {
            await stream.WriteAsync(body);
            stream.WriteByte((byte)'\n');
        }
        stream.Flush(flushToDisk: true);
    }

    /// <summary>
    /// The index over these entities: one line per id in the order they are sorted in, each naming where
    /// that entity's bytes will lie once the index itself is written before them.
    /// </summary>
    private static string Index(
        IReadOnlyList<KeyValuePair<Guid, Versioned<T>>> sorted,
        IReadOnlyList<byte[]> bodies)
    {
        var index = new StringBuilder();
        var offset = Head + (long)Entry * sorted.Count;
        foreach (var (stored, body) in sorted.Zip(bodies))
        {
            index.Append($"{stored.Key:N} {stored.Value.Version:N} {offset:D19} {body.Length:D10}\n");
            offset += body.Length + 1;
        }
        return index.ToString();
    }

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
}
