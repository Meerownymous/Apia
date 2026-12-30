using Marten.Schema;

namespace Apia.Postgres;

/// <summary>Whether Marten keeps the row of a deleted document and only marks it as deleted.</summary>
public sealed class KeepsDeletedRows(IDocumentType mapping)
    : FactEnvelope(() =>
        mapping is DocumentMapping { DeleteStyle: DeleteStyle.SoftDelete }
    );
