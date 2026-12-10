using Apia.Memory;
using SocialNetwork.Backend;
using SocialNetwork.Membership.UseCases.Members;

namespace SocialNetwork.Membership.Backend;

/// <summary>The members kept in a Postgres schema.</summary>
public sealed class PostgresMembershipMemory(string connection, string schema) : MemoryEnvelope(
    new IndexedPostgresMemory(
        connection,
        schema,
        new MembershipBlueprint(),
        options =>
            options.Schema.For<Member>()
                .Identity(member => member.MemberId)
    )
);
