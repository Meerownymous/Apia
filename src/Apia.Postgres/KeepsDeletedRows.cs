using Marten.Schema;

namespace Apia.Postgres;

/// <summary>Whether Marten only marks a deleted document and keeps its row.</summary>
public sealed class KeepsDeletedRows(IDocumentType mapping)
    : FactEnvelope(() =>
        mapping is DocumentMapping { DeleteStyle: DeleteStyle.SoftDelete }
    );
