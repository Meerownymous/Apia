using System.Text;
using Apia.Memory;

namespace Apia.Query;

/// <summary>Every entity of type T, the question a branch remembers when its use case streams a whole vault.</summary>
public sealed record AllEntities<T> : IAggregateQuery<T>
{
    public IAsyncEnumerable<T> Results(IRecall recall) => recall.Vault<T>().All();

    private bool PrintMembers(StringBuilder builder)
    {
        builder.Append("EntityType = ").Append(typeof(T).Name);
        return true;
    }
}
