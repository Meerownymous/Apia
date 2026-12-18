# A backend over distributed SQL

Apia has three backends: Ram, File and Postgres. It has no backend over a distributed SQL store such as CockroachDB,
YugabyteDB or TiDB.

## Why this is out of scope

Such a store spreads its rows over many servers and keeps one transaction across them. A memory on it could write
more than one database primary carries.

We do not want to pay for a bound that no app of ours reaches. One Postgres primary takes about 12 000 commits a second
at 64 commits at once ([ADR-0073](../docs/adr/0073-a-turn-on-a-database-stays-with-the-process-that-uses-it.md)). A
hot entity is modelled as facts of its own ([commutative-write.md](commutative-write.md)). Reads go to a replica
([ADR-0061](../docs/adr/0061-a-postgres-memory-reads-on-a-replica.md)).

The backend would cost us three things:

- The condition language is the set every backend translates
  ([ADR-0016](../docs/adr/0016-a-condition-reaches-a-backend-as-members-and-values.md)). A backend that translates
  less narrows it for Ram, File and Postgres too.
- A commit waits for the servers to agree. One commit takes longer than on one primary.
- A hot entity lives on one range. Every write to it pays for that agreement.

The Postgres backend also uses what a candidate would have to carry: advisory locks for the turn of all processes,
`Serializable` and `RepeatableRead`, the codes `40001`, `40P01` and `23505`, `select … for update`, and Marten.

We take the question up again once an app names a workload that one primary cannot carry.

## Prior requests

- #91: "Decide whether Apia gets a backend for distributed SQL"
