using Apia;
using Apia.Identity;
using Apia.Memory.Branch;
using Apia.Query;
using Marten;

namespace Apia.Postgres;

/// <summary>The units of work a Postgres memory hands out, each over a session of its own.</summary>
public sealed class PostgresBranches(IDocumentStore store, IIdentities identities, IOverrides overrides) : IBranches
{
    public IBranch Branch() => new PostgresBranch(store, identities, overrides, this);
}
