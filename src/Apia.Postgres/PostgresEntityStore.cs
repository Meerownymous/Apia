using System.Linq.Expressions;
using Apia;
using Marten;
using Marten.Schema;
using Marten.Storage;
using Npgsql;
using OneOf;

namespace Apia.Postgres;

/// <summary>
/// The persistence of entities of type T inside one Marten session. A write reaches the session
/// immediately and the database when the session saves, which is what makes a commit one transaction.
/// <para>
/// Asked for the versions of many ids, it makes two round trips however many ids it is given: one batch
/// in which Marten answers which of them it holds an entity for, and one query reading those entities'
/// versions from the type's own table. Marten is left to decide what it holds, so an entity it hides
/// stays hidden from a commit's comparison exactly as it is from a read.
/// </para>
/// </summary>
public sealed class PostgresEntityStore<T>(IDocumentSession session) : IEntityStore<T> where T : notnull
{
    public async Task<OneOf<Versioned<T>, NotFound>> Entity(Guid id)
    {
        var found = await session.LoadAsync<T>(id);
        return found is null
            ? new NotFound()
            : OneOf<Versioned<T>, NotFound>.FromT0(new Versioned<T>(found, await Version(found)));
    }

    public async Task<IReadOnlyDictionary<Guid, Guid>> Versions(IReadOnlyCollection<Guid> ids)
    {
        var wanted = ids.Distinct().ToArray();
        return wanted.Length == 0
            ? new Dictionary<Guid, Guid>()
            : await Stored(wanted);
    }

    public async IAsyncEnumerable<T> All()
    {
        foreach (var entity in await session.Query<T>().ToListAsync())
            yield return entity;
    }

    public async IAsyncEnumerable<T> Matching(Expression<Func<T, bool>> condition)
    {
        foreach (var entity in await session.Query<T>().Where(condition).ToListAsync())
            yield return entity;
    }

    public Task Write(IReadOnlyCollection<T> saved, IReadOnlyCollection<Guid> removed)
    {
        foreach (var entity in saved)
            session.Store(entity);
        foreach (var id in removed)
            session.Delete<T>(id);
        return Task.CompletedTask;
    }

    /// <summary>
    /// The version every one of these ids is stored at, read from the type's own table in one query.
    /// The table, the version's column and the tenant's are the ones Marten's own mapping names, so a
    /// store told to lay its documents out differently is read as it laid them out, and a type held per
    /// tenant answers for the session's tenant alone.
    /// </summary>
    private async Task<IReadOnlyDictionary<Guid, Guid>> Stored(Guid[] ids)
    {
        var mapping = session.DocumentStore.Options.FindOrResolveDocumentType(typeof(T));
        var query = new NpgsqlCommand(
            $"select d.id, d.{mapping.Metadata.Version.Name} from {mapping.TableName.QualifiedName} d "
            + $"where d.id = any(@ids){Tenanted(mapping)}");
        query.Parameters.AddWithValue("ids", ids);
        if (mapping.TenancyStyle == TenancyStyle.Conjoined)
            query.Parameters.AddWithValue("tenant", session.TenantId);
        var versions = new Dictionary<Guid, Guid>();
        await using var rows = await session.ExecuteReaderAsync(query);
        while (await rows.ReadAsync())
            versions[rows.GetGuid(0)] = rows.GetGuid(1);
        return versions;
    }

    /// <summary>The clause confining the query to the session's tenant, empty for a type held once.</summary>
    private static string Tenanted(IDocumentType mapping)
        => mapping.TenancyStyle == TenancyStyle.Conjoined
            ? $" and d.{mapping.Metadata.TenantId.Name} = @tenant"
            : string.Empty;

    private async Task<Guid> Version(T entity)
        => await session.MetadataForAsync(entity) is { } metadata
            ? metadata.CurrentVersion
            : throw new InvalidOperationException(
                $"Marten reported no metadata for the {typeof(T).Name} it had just loaded, so the version "
                + "it is stored at is unknown. A commit could not tell whether it changed underneath the "
                + "branch, and silently reporting it unchanged would be worse than failing here.");
}
