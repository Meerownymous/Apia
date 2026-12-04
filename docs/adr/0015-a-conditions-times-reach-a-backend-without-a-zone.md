---
status: accepted
---

# A condition's times reach a backend without a zone

The same load harness asked for the posts of one author with a condition over `CreatedAt`, a `DateTime`
of `DateTimeKind.Utc`. In RAM and from a file it answered. On Postgres it threw
`Marten.Exceptions.InvalidUtcDateTimeUsageException`, over an Npgsql refusal that says what the matter
is: "Cannot write DateTime with Kind=UTC to PostgreSQL type 'timestamp without time zone'". Marten
stores a `DateTime` as a timestamp without a time zone, so an instant that states its zone has no
meaning to compare against, and Npgsql refuses to guess. A condition every .NET author writes —
`post.CreatedAt > cutoff`, with `cutoff` from `DateTime.UtcNow` — therefore passed in tests and threw in
production, which is the very pair ADR-0005 was written about.

A `DateTime` compares by its clock: .NET's own comparison reads the ticks and ignores the kind, in RAM
and over what a file deserialises alike. RAM is the backend the contract is read off, so the answer
the other backends owe is the one RAM gives. We decided that a condition's times reach every backend
stated the way RAM already reads them:

- Before a condition goes down to a backend, every time in it that the entity read is not named in is
  evaluated and restated as the clock time it stands for, with its kind dropped.
- A time the entity read is named in — a member of the entity, like `post.CreatedAt` — is left alone.
  It is the stored value, and no zone is being compared there.
- The restating happens in `Memory`, where every read of every backend hands its conditions out, so a
  caller's condition and the condition a scope states are restated alike and no backend has a rule of
  its own.

## Considered Options

- **Refuse the condition on every backend instead**, as ADR-0005 does for a condition no backend can
  translate. Rejected: a UTC `DateTime` is the normal way to name an instant in .NET, and the answer
  RAM gives it is the right one. Refusing what every author writes closes the divergence by taking the
  feature away.
- **Catch Marten's refusal and filter in process.** Rejected: it answers correctly and reads the whole
  type to do it, so a condition over a time quietly costs what ADR-0013 just stopped a point read from
  costing.
- **Have the use case store `DateTimeOffset`**, as Npgsql's own note suggests. Rejected: the stored
  types are the use case's, and a backend may not dictate them. It stays open to an author who wants
  the zone kept.
- **Configure Marten to map `DateTime` to a timestamp with a time zone.** Rejected: the document store
  is the use case's to configure — ADR-0003 — so a rule Apia depends on cannot live there.

## Consequences

A condition over a time now answers the same on all three backends, which
`Vault_Matching_StreamsOnlyEntitiesSatisfyingTheCondition_WhenItNamesAnInstantInUtc` pins on each of
them. The comparison is of clock times, so an author who stores local times and asks with a UTC
instant gets the comparison RAM always gave them, and no zone arithmetic happens anywhere.

A time that stands on its own is evaluated once, where a condition compiled in RAM used to evaluate it
once per entity: `post.CreatedAt > DateTime.UtcNow` now names one instant for the whole read on every
backend.

`ValuedCondition` walks the shapes a condition written as a C# lambda can hold. A node of any other
shape is left as it stands and counted as naming the entity, so it is never evaluated — a condition
built by hand out of such a node keeps whatever zone it carries, and Postgres will refuse it as before.

The class was called `ZonelessCondition` while a time was the one value it restated.
docs/adr/0016-a-condition-reaches-a-backend-as-members-and-values.md widened it to every piece the
entity read is not named in, because Marten parses such a piece where it can read no value, and
dropping a time's zone is now what happens to one kind of value among all of them.
