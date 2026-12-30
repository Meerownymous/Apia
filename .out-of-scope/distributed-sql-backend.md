# A backend over a distributed SQL database

Apia has three backends: Ram, File and Postgres. It has no backend over a distributed SQL database such as
CockroachDB, YugabyteDB or TiDB.

## Why this is out of scope

Such a database spreads its entities over many servers and commits across all of them in one transaction. A memory on
it could handle more commits than one Postgres server.

None of our applications reaches the limit of one Postgres server, so we don't want to pay for going beyond it. One
Postgres server handles about 12 000 commits a second at 64 commits at once
([ADR-0073](../docs/adr/0073-a-turn-on-a-database-stays-with-the-process-that-uses-it.md)). Each like of a hot entity is
a separate entity ([commutative-write.md](commutative-write.md)). A recall can read from a replica
([ADR-0061](../docs/adr/0061-a-postgres-memory-reads-on-a-replica.md)).

The backend would cost us three things:

- The condition language only contains what every backend can translate
  ([ADR-0016](../docs/adr/0016-a-condition-reaches-a-backend-as-members-and-values.md)). If a new backend translates
  less, the language shrinks for Ram, File and Postgres too.
- A commit waits until the servers agree. So a single commit takes longer than on one Postgres server.
- A hot entity is stored on one server. Every commit to it waits for that agreement.

Such a database would also have to support everything that the Postgres backend uses:

- advisory locks for the turn of every process
- `Serializable` and `RepeatableRead`
- the codes `40001`, `40P01` and `23505`
- `select … for update`
- Marten

We will ask the question again when an application needs more commits than one Postgres server can handle.

## Prior requests

- #91: "Decide whether Apia gets a backend for distributed SQL"
