using Apia;
using Apia.Identity;
using Apia.Memory.Branch;
using Apia.Memory.Store;
using Apia.Query;
using Marten;

namespace Apia.Postgres;

/// <summary>The write entry of a Postgres memory, handing out branches that commit through one shared turn.</summary>
public sealed class PostgresBranches(
    IDocumentStore store, IIdentities identities, IOverrides overrides, IGuard commits) : IBranches
{
    public IBranch Branch() => new PostgresBranch(store, identities, overrides, commits);
}
