using System.Data;
using System.Data.Common;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Store;
using Marten.Internal;
using Marten.Internal.Operations;
using Marten.Schema;
using Marten.Storage;
using Weasel.Postgresql;

namespace Apia.Postgres;

/// <summary>
/// The given reads of one entity, verified by the database; a <see cref="DBConcurrencyException"/> has the moved
/// reads in its data under <c>typeof(Changed)</c>.
/// </summary>
public sealed class ReadVerifyingOperation(IDocumentType mapping, Type entity, Reads reads) : IStorageOperation
{
    // BatchCommittingTransformOperation asks the setting, which says yes for the rest of the transaction.
    private const string MOVED_READ_SETTING = "apia.moved_read";

    // Marten's interface asks for the property; it names the entities whose table is asked.
    public Type DocumentType => mapping.DocumentType;

    public void ConfigureCommand(ICommandBuilder builder, IMartenSession session)
    {
        // The stored rows are read through the key ahead of the comparison, so the transaction depends on them alone.
        builder.Append(
            $"with stored as materialized (select d.id, d.{mapping.Metadata.Version.Name} as version "
            + $"from {mapping.TableName.QualifiedName} d where d.id = any("
        );
        builder.AppendParameter(
            new ReadIds(reads)
                .ToArray()
        );
        builder.Append(")");
        if (mapping.TenancyStyle == TenancyStyle.Conjoined)
        {
            builder.Append($" and d.{mapping.Metadata.TenantId.Name} = ");
            builder.AppendParameter(session.TenantId);
        }
        builder.Append(
            string.Concat(
                new MartenFilterClauses(mapping, entity)
            )
        );
        // The answer is one row: Npgsql loses count of its prepared statements where a batch fails between two rows.
        builder.Append(
            ") select coalesce(array_agg(r.id), '{}'), "
            + $"case when count(*) > 0 then set_config('{MOVED_READ_SETTING}', 'yes', true) end from unnest("
        );
        builder.AppendParameter(
            reads.Found.Keys.Concat(reads.Absent)
                .ToArray()
        );
        builder.Append(", ");
        // The version of all zeroes stands for an absent entity.
        builder.AppendParameter(
            reads.Found.Values.Concat(
                reads.Absent.Select(_ => Guid.Empty)
            ).ToArray()
        );
        builder.Append(
            ") as r(id, version) left join stored on stored.id = r.id "
            + $"where coalesce(stored.version, '{Guid.Empty}') <> r.version"
        );
    }

    public void Postprocess(DbDataReader reader, IList<Exception> exceptions)
    {
        reader.Read();
        Report(
            reader.GetFieldValue<Guid[]>(0),
            exceptions
        );
    }

    public async Task PostprocessAsync(DbDataReader reader, IList<Exception> exceptions, CancellationToken token)
    {
        await reader.ReadAsync(token);
        Report(
            await reader.GetFieldValueAsync<Guid[]>(0, token),
            exceptions
        );
    }

    public OperationRole Role() => OperationRole.Other;

    /// <summary>Adds the refusal to the batch's exceptions where a read has moved.</summary>
    private void Report(Guid[] movedIds, IList<Exception> exceptions)
    {
        if (movedIds.Length > 0)
            exceptions.Add(
                new DBConcurrencyException($"A read of {entity.Name} has moved since the branch made it.")
                {
                    Data =
                    {
                        [typeof(Changed)] = movedIds.Distinct()
                            .Select(id => new Changed(entity, id))
                            .ToList()
                    }
                }
            );
    }
}
