using Apia.Identity;
using Apia.Memory;
using Apia.Memory.Blueprint;
using Apia.Memory.Scope;
using Apia.Memory.Store;
using Apia.Query;
using Marten;
using OneOf;

namespace Apia.Postgres;

/// <summary>Warps for the <see cref="NewestByKeyQuery{T,TKey}"/> of every kind of entity.</summary>
public sealed class NewestByKeyWarps(
    IDocumentStore recallDocuments,
    IDocumentStore memorizingDocuments,
    IIdentities identities,
    IBlueprint blueprint,
    IChangeStagingStores<IDocumentSession> changeStagingStores
) : IWarps
{
    private readonly EmptyWarps noWarps = new();

    public OneOf<IAsyncEnumerable<T>, None> Results<T>(IAggregateQuery<T> query, IRecall recall, IScopes scopes) =>
        query.Results(
            new NewestByKeyWarp<T>(recallDocuments, memorizingDocuments, identities, blueprint, changeStagingStores),
            recall,
            scopes
        );

    public OneOf<Task<T>, None> Result<T>(IProjectionQuery<T> query, IRecall recall, IScopes scopes) =>
        noWarps.Result(query, recall, scopes);
}
