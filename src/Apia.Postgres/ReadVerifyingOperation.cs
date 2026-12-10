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
/// The given reads of one table, verified by the database; where one has moved, a <see
/// cref="DBConcurrencyException"/> carries every moved one in its data under the key <c>typeof(Changed)</c>.
/// </summary>
public sealed class ReadVerifyingOperation(IDocumentType mapping, Reads reads) : IStorageOperation
{
    // Marten's interface asks for the property; it names the entities whose table is asked.
    public Type DocumentType => mapping.DocumentType;

    public void ConfigureCommand(ICommandBuilder builder, IMartenSession session)
    {
        builder.Append(
            $"select d.id, d.{mapping.Metadata.Version.Name} from {mapping.TableName.QualifiedName} d where d.id = any("
        );
        builder.AppendParameter(
            new ReadIds(reads)
                .ToArray()
        );
        builder.Append(")");
        if (mapping.TenancyStyle != TenancyStyle.Conjoined)
            return;
        builder.Append($" and d.{mapping.Metadata.TenantId.Name} = ");
        builder.AppendParameter(session.TenantId);
    }

    public void Postprocess(DbDataReader reader, IList<Exception> exceptions)
    {
        var stored = new Dictionary<Guid, Guid>();
        while (reader.Read())
            stored[reader.GetGuid(0)] = reader.GetGuid(1);
        Report(stored, exceptions);
    }

    public async Task PostprocessAsync(DbDataReader reader, IList<Exception> exceptions, CancellationToken token)
    {
        var stored = new Dictionary<Guid, Guid>();
        while (await reader.ReadAsync(token))
            stored[reader.GetGuid(0)] = reader.GetGuid(1);
        Report(stored, exceptions);
    }

    public OperationRole Role() => OperationRole.Other;

    /// <summary>Adds the refusal to the batch's exceptions where the stored versions contradict a read.</summary>
    private void Report(IReadOnlyDictionary<Guid, Guid> stored, IList<Exception> exceptions)
    {
        var movedReads = new StaleIds(reads, stored)
            .Select(id => new Changed(mapping.DocumentType, id))
            .ToList();
        if (movedReads.Count > 0)
            exceptions.Add(
                new DBConcurrencyException($"A read of {mapping.DocumentType.Name} has moved since the branch made it.")
                {
                    Data = { [typeof(Changed)] = movedReads }
                }
            );
    }
}
