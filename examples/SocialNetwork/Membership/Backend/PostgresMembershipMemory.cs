using Apia.Memory;
using Apia.Postgres;

namespace SocialNetwork.Membership.Backend;

/// <summary>The members kept in a Postgres schema.</summary>
public sealed class PostgresMembershipMemory(string connection, string schema) : MemoryEnvelope(
    new PostgresMemory(
        connection,
        schema,
        new MembershipBlueprint()
    )
);
