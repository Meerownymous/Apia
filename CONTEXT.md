# Apia

Apia implements the **External Memory Pattern**. All state of an application, persistent or volatile,
goes through one object, the **Memory**, with one memory per bounded context. Use cases model the problem
domain and nothing else. Everything they store is an **Entity**. Speed, caching, locking and the choice of
storage are infrastructure, and Apia owns them.

Every **Backend** behaves the same for a use case, so a test prepares its state in RAM and the same
behaviour holds on disk or in a database. An application starts in RAM and moves to files and then to a
database by changing its composition alone. When it hits a bottleneck, it replaces single parts at
**Seams**, and no use case changes. The promise holds up to what one database primary carries: one
memory, one transaction.

## Language

**Entity**:
Everything a **Memory** stores, identified by a Guid. Seen from a use case there is no other kind of
stored state: speed, caching and locking are the memory's own concern, never something a use case sees.
_Avoid_: Record, document, item, content

**Blob**:
An **Entity** whose content is opaque raw data of any size, video included, read and written as a stream
and never searched by condition. Names a shape: a blob may be the main content or a side
note. Each kind of blob is an entity type of its own. Stands on its own: other entities refer to it by
its id, and it outlives them until it is deleted itself.
_Avoid_: Attachment (names a role), streamable, asset, file, binary

**Memory**:
The single object all state of one bounded context goes through. One per bounded context; a use case
that has to write through two memories has its context boundary in the wrong place. Composed once and
handed out as its two sides, the **Recall** and the units of work; a use case is given one of them and
states by that which it is. In code it is `IMemory`; `RamMemory`, `FileMemory` and `PostgresMemory` say
which medium holds the entities.
_Avoid_: Repository, context, store (store is narrower, see below)

**Recall**:
What a **Memory** gives back: everything it holds, asked as a **Query** or read through a **Vault**.
What a use case that only reads is given, and what a **Branch** hands one that writes. It writes nothing
and opens no unit of work, so a writing use case has no read its commit cannot protect. See
[ADR-0007](docs/adr/0007-writing-has-its-own-entry.md).
_Avoid_: Reader, read model, read side, query side

**Backend**:
The technique a **Memory** keeps its entities with: in process, on disk or in a database. Every backend
behaves the same for a use case; they differ only in speed, durability and scale.
_Avoid_: Provider, adapter, storage technique

**Seam**:
A place beneath the **Memory** where one part can be replaced by a specialised one, for speed or for a
backend's strengths, without any use case noticing. There are four: the **Backend**, the **Store** of one
entity type, a **Query** (through an **Override**) and the **Scope**. A seam may have further seams
beneath it. Writing has no seam: a use case only ever saves.
_Avoid_: Theme, hook, plug-in point

**Vault**:
Read access to the entities of a single type within a memory.

**Condition**:
What a read of a **Vault** narrows by, written in Apia's **Condition language**: a member of the entity
read, a value — any piece naming no parameter, which reaches every backend as the value it evaluates to
— comparisons of those joined with `&&`, `||` and `!`, and the narrowing reads of a string beside a
containment test over a collection of values. A construct outside the language stops the read naming it,
on every backend alike, so that green in RAM means green on Postgres. A **Scope** states its rule in the
same language.
_Avoid_: Predicate, filter, expression, where clause

**Store**:
The persistence of a single entity type inside one backend. Below the vault, never seen by a use case.
Commits in one transaction with every other store of its memory: one memory, one transaction.

**Branch**:
A unit of work, and the only way to write. Changes staged on it are layered over the committed state for
anyone reading through it, and reach the stores only on commit. A use case that writes is given the
memory's source of branches and reads only through the branch it opens, so every decision it makes is
one a commit can protect. That source is `IBranches`, a memory's write entry.

**Turn**:
Use of the stores of one memory, for the span of a piece of work, by as many pieces at once as the
medium carries. A commit has it across its comparison and its write, so nothing comes between them.
What it spans is the medium's: a process for a memory held in it, a directory for one on disk, a
connection of the pool for one in a database. In code it is `IGuard`, which says what it does for the
work handed to it; `ProcessGuard`, `DirectoryGuard` and `SharedDirectoryGuard` say what is taken and who
may hold it at once. One piece at a time in process and on disk; on Postgres as many commits as the
pool carries, which is the width a memory is composed with — see
[ADR-0017](docs/adr/0017-a-postgres-memory-commits-as-widely-as-its-pool-carries.md).

Reads reach the stores on the terms their medium sets, and every medium owes a read the same answer: one
commit's changes whole, or none of them. In process a read takes that same sole use, because the writes
of a commit there are what makes it visible. On disk the moves that make a commit visible are what a
read is kept clear of: the publication takes a lock file of its own alone — `DirectoryGuard` — and a
read takes that file together with every other read — `SharedDirectoryGuard` — so any number of reads
run at once and the half-published directory exists only while no read can be in it. On Postgres a read
takes nothing at all, because a commit's writes are invisible until its transaction commits. See
[ADR-0012](docs/adr/0012-a-read-waits-for-a-publication.md).

**Commit step**:
What holds a commit's comparison and its write together so that nothing comes between them. One per
backend, because the medium is what makes it indivisible: a turn the commits of one memory take in
process, a serializable transaction on Postgres.

**Commit**:
The flush of a branch. Either every staged change takes effect or none does. Comparing what the branch
read against what is stored and writing its changes are one step, so two commits competing for the same
entity end as one commit and one **Stale**, never as two commits.

**Stale**:
The outcome of a commit whose branch read an entity that changed underneath it, read an id as absent
that has since been given one, or asked a query whose answer would now be different. Names every read
that went stale. A domain outcome the use case answers: a memory never repeats a branch on its own.

**Changed**:
An entity a branch read that another branch has written since, named by entity type and id. What a
stale outcome carries. An id the branch read as absent is named no differently from one it read at a
version.

**Absent**:
An id a branch read that held no entity. Remembered as read, so that an entity arriving under it before
the branch commits goes stale like any other change.
_Avoid_: Missing, empty, not found (NotFound is what a read answers; Absent is what a branch remembers)

**Query**:
A question asked of a **Memory**, carrying its own storage-agnostic implementation: an **Aggregate** or a
**Projection**. Names the entity types it reads; reading any other type is an error on every backend.

**Aggregate**:
A **Query** returning many results.

**Projection**:
A **Query** returning exactly one computed result. Has no identity and is never written.
_Avoid_: View

**Override**:
An optional backend-specific implementation of an **Aggregate** or **Projection**, chosen when the memory
is composed. Never visible to a use case: it answers within every **Scope** in force, exactly as the query
it replaces would.

**Scope**:
The rule deciding which entities are visible, writable and deletable for a given filter value.

**Filter**:
The value a scope is evaluated against, such as the id of the signed-in user.
