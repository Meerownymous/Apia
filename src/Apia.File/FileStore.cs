using System.Linq.Expressions;
using System.Text.Json;
using Apia;
using Apia.Identity;
using Apia.Memory.Store;
using OneOf;

namespace Apia.File;

/// <summary>
/// The on-disk persistence of entities of type T, as JSON in a single file per type. A write serialises
/// the whole type into a file beside the type's own and hands that to the memory's publication, which
/// moves it over the type's file once every type the commit touched has one written. A write that fails
/// therefore leaves the previously stored entities untouched, and so does a commit that fails while
/// writing a later type.
/// <para>
/// Exclusion is the turn's, not this store's: every read and every commit of the memory holds the
/// directory's turn, so nothing here guards against another caller of its own.
/// </para>
/// </summary>
public sealed class FileStore<T>(string directory, IIdentity<T> identity, IPublication publication)
    : IStore<T>
{
    private readonly string path = Path.Combine(directory, $"{typeof(T).Name}.json");
    private static readonly JsonSerializerOptions JsonOptions =
        new() { WriteIndented = true, PropertyNameCaseInsensitive = true };

    public async Task<OneOf<Versioned<T>, NotFound>> Entity(Guid id)
        => (await Read()).TryGetValue(id, out var stored)
            ? OneOf<Versioned<T>, NotFound>.FromT0(stored)
            : new NotFound();

    public async IAsyncEnumerable<T> All()
    {
        foreach (var stored in (await Read()).Values)
            yield return stored.Entity;
    }

    public IAsyncEnumerable<T> Matching(Expression<Func<T, bool>> condition) => All().Where(condition.Compile());

    public async Task Write(IReadOnlyCollection<T> saved, IReadOnlyCollection<Guid> removed)
        => publication.Stage(new PendingMove(await Written(Entities(await Read(), saved, removed)), path));

    private async Task<Dictionary<Guid, Versioned<T>>> Read()
    {
        // A publication an earlier run left unfinished is finished before anything is read from this
        // type's file, so a read never answers from a commit that was only half published.
        await publication.Resume();
        if (!System.IO.File.Exists(path))
            return new Dictionary<Guid, Versioned<T>>();
        await using var stream = System.IO.File.OpenRead(path);
        return await JsonSerializer.DeserializeAsync<Dictionary<Guid, Versioned<T>>>(stream, JsonOptions)
               ?? new Dictionary<Guid, Versioned<T>>();
    }

    /// <summary>The stored entities as they stand once these changes are applied to them.</summary>
    private Dictionary<Guid, Versioned<T>> Entities(
        Dictionary<Guid, Versioned<T>> stored,
        IEnumerable<T> saved,
        IEnumerable<Guid> removed)
    {
        foreach (var entity in saved)
            stored[identity.Of(entity)] = new Versioned<T>(entity, Guid.NewGuid());
        foreach (var id in removed)
            stored.Remove(id);
        return stored;
    }

    /// <summary>The file these entities were serialised into, beside the one it is to replace.</summary>
    private async Task<string> Written(Dictionary<Guid, Versioned<T>> stored)
    {
        Directory.CreateDirectory(directory);
        var pending = Path.Combine(directory, $"{typeof(T).Name}.{Guid.NewGuid():N}.pending");
        try
        {
            await Serialize(stored, pending);
            return pending;
        }
        catch
        {
            Discard(pending);
            throw;
        }
    }

    private static async Task Serialize(Dictionary<Guid, Versioned<T>> stored, string target)
    {
        await using var stream = System.IO.File.Open(target, FileMode.Create, FileAccess.Write);
        await JsonSerializer.SerializeAsync(stream, stored, JsonOptions);
        stream.Flush(flushToDisk: true);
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
