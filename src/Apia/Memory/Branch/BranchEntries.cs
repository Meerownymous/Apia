using Apia.Identity;
using Apia.Memory.Store;
using OneOf;

namespace Apia.Memory.Branch;

/// <summary>The entries one branch staged for entities of type T, each saved entity kept under the id its identity gives.</summary>
public sealed class BranchEntries<T>(IIdentity<T> identity) : IStagedEntries<T>
{
    private readonly IEntitiesById<T> saved = new LatestSaved<T>(identity);
    private readonly HashSet<Guid> removed = new();
    private readonly Dictionary<Guid, Guid> found = new();
    private readonly HashSet<Guid> absent = new();

    public void Save(T entity) => saved.Hold(entity);

    public void Remove(Guid id)
    {
        saved.Drop(id);
        removed.Add(id);
    }

    public void Note(Guid id, OneOf<Guid, None> version) =>
        version.Switch(
            at => found[id] = at,
            _ => absent.Add(id)
        );

    public StagedWrites<T> Writes() => new(saved.Entities(), removed);

    public Reads Reads() => new(found, absent);
}
