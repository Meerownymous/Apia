using System.Data.Common;
using Marten.Internal;
using Marten.Internal.Operations;
using Marten.Schema;
using Marten.Storage;
using Weasel.Postgresql;

namespace Apia.Postgres;

/// <summary>
/// The question for the version each id is stored at, sent in the batch of the session's writes and answered
/// into the given versions once the batch has run; queued ahead of the writes, it reads what they replace.
/// </summary>
public sealed class BatchedVersions(IDocumentType mapping, Guid[] ids, IDictionary<Guid, Guid> versions)
    : IStorageOperation
{
    // Marten's interface asks for the property; it names the type whose table is asked.
    public Type DocumentType => mapping.DocumentType;

    public void ConfigureCommand(ICommandBuilder builder, IMartenSession session)
    {
        builder.Append(
            $"select d.id, d.{mapping.Metadata.Version.Name} from {mapping.TableName.QualifiedName} d where d.id = any(");
        builder.AppendParameter(ids);
        builder.Append(")");
        if (mapping.TenancyStyle != TenancyStyle.Conjoined)
            return;
        builder.Append($" and d.{mapping.Metadata.TenantId.Name} = ");
        builder.AppendParameter(session.TenantId);
    }

    public void Postprocess(DbDataReader reader, IList<Exception> exceptions)
    {
        while (reader.Read())
            versions[reader.GetGuid(0)] = reader.GetGuid(1);
    }

    public async Task PostprocessAsync(DbDataReader reader, IList<Exception> exceptions, CancellationToken token)
    {
        while (await reader.ReadAsync(token))
            versions[reader.GetGuid(0)] = reader.GetGuid(1);
    }

    public OperationRole Role() => OperationRole.Other;
}
