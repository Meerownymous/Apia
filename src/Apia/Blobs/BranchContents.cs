using OneOf;

namespace Apia.Blobs;

/// <summary>The raw data one branch staged in the given contents, removed again where its commit leaves it unnamed.</summary>
public sealed class BranchContents(IContents contents) : IStagedContents
{
    private readonly Dictionary<(Type, Guid), Guid> latest = new();
    private readonly List<Guid> staged = new();
    private readonly HashSet<Guid> released = new();

    public async Task<IContent> Content<T>(Guid blob, Stream raw)
    {
        var location = Guid.NewGuid();
        // Noted before the write, so a write that fails part-way is removed with the rest.
        staged.Add(location);
        await contents.Write(location, raw);
        latest[(typeof(T), blob)] = location;
        return new StoredContent(contents, location);
    }

    public OneOf<Guid, None> Location<T>(Guid blob) =>
        latest.TryGetValue((typeof(T), blob), out var location)
            ? location
            : new None();

    public void Release(Guid location) => released.Add(location);

    public Task Tidy() =>
        contents.Remove(
            staged.Except(latest.Values)
                .Concat(released)
                .Distinct()
                .ToList()
        );

    public Task Discard() => contents.Remove(staged.ToList());
}
