using System.Reflection;
using Apia.Memory.Store;
using Marten.Schema;

namespace Apia.Postgres;

/// <summary>SQL expressions that Marten indexes for the members of an entity, one for each member.</summary>
// Postgres uses an index only if a statement repeats its expression.
public sealed class IndexExpressions(IDocumentType entity, IReadOnlyCollection<MemberInfo> members)
    : ReadOnlyCollectionEnvelope<string>(() =>
        entity is DocumentMapping mapping && members.Count > 0
            ? new ComputedIndex(
                mapping,
                members.Select(member => new[] { member })
                    .ToArray()
            ).Columns
            : []
    );
