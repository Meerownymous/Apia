using Marten.Schema;

namespace Apia.Postgres;

/// <summary>The fact that Marten keeps the row of a deleted document and marks it.</summary>
public sealed class KeepsDeletedRows(IDocumentType mapping)
    : FactEnvelope(() =>
        // Marten states how it deletes on the class of its mapping alone.
#pragma warning disable STRICT1022
        mapping is DocumentMapping { DeleteStyle: DeleteStyle.SoftDelete }
#pragma warning restore STRICT1022
    );
