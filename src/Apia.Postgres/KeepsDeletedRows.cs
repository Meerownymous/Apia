using Marten.Schema;

namespace Apia.Postgres;

/// <summary>The fact that Marten only marks a deleted document and keeps its row.</summary>
public sealed class KeepsDeletedRows(IDocumentType mapping)
    : FactEnvelope(() =>
        // Only the class of Marten's mapping tells how it deletes.
#pragma warning disable STRICT1022
        mapping is DocumentMapping { DeleteStyle: DeleteStyle.SoftDelete }
#pragma warning restore STRICT1022
    );
