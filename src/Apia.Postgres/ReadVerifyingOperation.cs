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
/// The reads a writing of one entity type stands on, asked in the batch of that writing and ahead of it; a read
/// that has moved refuses the batch once it has run, with a <see cref="DBConcurrencyException"/> whose data holds
/// every moved read of the type under the key <c>typeof(Changed)</c>.
/// </summary>
public sealed class ReadVerifyingOperation(IDocumentType mapping, Reads read) : IStorageOperation
{
    // Marten's interface asks for the property; it names the type whose table is asked.
    public Type DocumentType => mapping.DocumentType;

    public void ConfigureCommand(ICommandBuilder builder, IMartenSession session)
    {
        builder.Append(
            $"select d.id, d.{mapping.Metadata.Version.Name} from {mapping.TableName.QualifiedName} d where d.id = any("
        );
        builder.AppendParameter(
            new ReadIds(read)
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
        var moved = new MovedReads(read, stored)
            .Select(id => new Changed(mapping.DocumentType, id))
            .ToList();
        if (moved.Count > 0)
            exceptions.Add(
                new DBConcurrencyException($"A read of {mapping.DocumentType.Name} has moved since the branch made it.")
                {
                    Data = { [typeof(Changed)] = moved }
                }
            );
    }
}
