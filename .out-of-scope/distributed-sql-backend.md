# A backend over a distributed SQL database

Apia has three backends: Ram, File and Postgres. It has no backend over a distributed SQL database such as
CockroachDB, YugabyteDB or TiDB.

## Why this is out of scope

Such a database spreads its entities over many servers and commits across all of them in one transaction. A memory on
it could commit more than one Postgres server takes.

We do not want to pay for a limit that no application of ours reaches. One Postgres server takes about 12 000 commits a
second at 64 commits at once ([ADR-0073](../docs/adr/0073-a-turn-on-a-database-stays-with-the-process-that-uses-it.md)).
Each like of a hot entity is an entity of its own ([commutative-write.md](commutative-write.md)). A recall reads on a
replica ([ADR-0061](../docs/adr/0061-a-postgres-memory-reads-on-a-replica.md)).

The backend would cost us three things:

- The condition language is what every backend translates
  ([ADR-0016](../docs/adr/0016-a-condition-reaches-a-backend-as-members-and-values.md)). A backend that translates
  less narrows it for Ram, File and Postgres too.
- A commit waits until the servers agree. One commit takes longer than on one Postgres server.
- A hot entity lies on one server. Every commit to it waits for that agreement.

The Postgres backend also uses what such a database would have to give: advisory locks for the turn of every process,
`Serializable` and `RepeatableRead`, the codes `40001`, `40P01` and `23505`, `select … for update`, and Marten.

We ask the question again once an application needs more commits than one Postgres server takes.

## Prior requests

- #91: "Decide whether Apia gets a backend for distributed SQL"
