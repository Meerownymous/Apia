# Apia

Apia implements the **External Memory Pattern**: all state of an application goes through one
**Memory**, and use cases model only the domain. Every **Backend** behaves the same, so an application
starts in RAM, moves to files and a database by recomposing, and replaces parts at **Seams** as it grows.
One memory, one transaction.

## Language

**Entity**:
Everything a **Memory** stores, identified by a Guid.
_Avoid_: Record, document, item, content

**Blob**:
An **Entity** of opaque raw data of any size, read and written as a stream; an entity of its own,
referred to by id.
_Avoid_: Attachment, streamable, asset, file, binary

**Contents**:
Where the raw data of **Blobs** lies: a **Memory** brings its own, and a `BlobFeature` may name others (`IContents`).
_Avoid_: Blob store, bucket

**Blueprint**:
The plan of a **Memory**: each **Entity** with its id, its **Indexes** and its **Features** (`IBlueprint`,
`EntityBlueprint<T>`). Every **Backend** builds its memory from the same blueprints.
_Avoid_: Mapping, schema, registration, model, setup, configuration

**Feature**:
A service a **Memory** gives an **Entity** on top of storing it: `BlobFeature` keeps its blobs, `SeldomWrittenFeature`
answers a read of all of them again (`IFeature`).
_Avoid_: Plugin, extension, capability

**Index**:
One member of an **Entity**, or several together, by which a **Memory** finds the entities carrying given values;
the id is one. It changes only how fast a **Memory** answers.
_Avoid_: Lookup, key

**Memory**:
The one object an application's state goes through, handed out as a **Recall** or as a **Memorizing**
(`IMemory`; `RamMemory`, `FileMemory`, `PostgresMemory`).
_Avoid_: Repository, context, store

**Theory memory**:
A **Backend** at one location, such as a directory or a database schema, in which a test builds a **Blueprint**
into a **Memory** (`ITheoryMemory`, in `Apia.Test.Shared`).
_Avoid_: Storage, storage technique, provider

**Scenario**:
Entities to start from, made of **Seeds** and smaller scenarios, planted into a **Memory** in one **Commit**.
_Avoid_: Fixture, priming, test data

**Seed**:
One **Entity** of a **Scenario**.

**Belonging**:
Entities planted along with a seeded **Entity** and built from it: a timeline's posts take its id.

**Recall**:
A **Memory** to read from: it answers a **Query** and reads its **Entities**. Reading use cases get it from the
memory, writing ones from a **Branch** ([ADR-0007](docs/adr/0007-writing-has-its-own-entry.md)).
_Avoid_: Reader, read model, read side, query side

**Backend**:
The medium a **Memory** keeps its entities in: process, disk or database; they differ in speed,
durability and scale.
_Avoid_: Provider, adapter, storage technique

**Seam**:
A place beneath the **Memory** where a part is replaced by a specialised one: the **Backend**, a
**Store**, a **Query** through a **Warp**, the **Scope**.
_Avoid_: Theme, hook, plug-in point

**Entities**:
Read access to what a **Memory** keeps of one **Entity**; the store keeps them, the entities ask it. A read of
several answers them ascending by id, on every backend alike.
_Avoid_: Vault, repository

**Condition**:
A rule that picks the entities a read returns: `post.AuthorId == author`. Every backend answers a condition in Apia's
**Condition language** alike, and an entity that allows **Unwarped filtering** answers every other one too.
_Avoid_: Predicate, filter, expression, where clause

**Unwarped filtering**:
A read loads what the backend narrows by the **Condition language** and tests the rest of a **Condition** in the
app. An entity allows it in its **Blueprint**: `.AllowingUnwarpedFiltering()`.
_Avoid_: Sifting, in-memory filtering

**Store**:
The persistence of one **Entity** in one backend, committing in its memory's one transaction.

**Change set**:
The changes of several **Stores**, staged together and written as one: the files of a directory
(`IFileChangeSet`), the writings in the process (`IWritingChangeSet`), a session of Marten
(`IDocumentSession`).
_Avoid_: Target, staged files, staged writings

**Added store**:
The **Store** an application adds for one **Entity**, staging in the **Change set** of its memory
(`IChangeStagingStores`).
_Avoid_: Specialised store, targeted store, change set store

**Branch**:
A unit of work and the way to write: reads through it see its staged changes, and a commit makes them
real (`IMemorizing` gives a new one).

**Memorizing**:
The side of a **Memory** that takes changes: it gives a new **Branch** for each unit of work (`IMemorizing`).
_Avoid_: Branches, entry, writing

**Turn**:
The use of a memory's stores for one piece of work, shared by as many pieces as the medium carries, among every memory
on one process, directory or database (`IGuard`; `ProcessGuard`, `DirectoryGuard`, `SharedDirectoryGuard`,
`DatabaseGuard`, `SharedProcessGuard`, `PublicationAwaitingGuard`, `JoinedGuard`, `LambdaGuard`, `LambdaPairGuard`). Every read sees a commit whole
([ADR-0012](docs/adr/0012-a-read-waits-for-a-publication.md),
[ADR-0017](docs/adr/0017-a-postgres-memory-commits-as-widely-as-its-pool-carries.md)).

**Commit**:
The flush of a branch, all or nothing, its comparison and its write made one step in each **Backend**'s own way
(`ICommit`); of two commits racing for one entity, one commits and one is
**Stale**.

**Stale**:
The outcome of a commit whose reads went out of date, naming each **Changed** entity and each **Changed answer**;
the use case decides what follows, and Apia never repeats a branch.

**Changed**:
An entity a branch read that another branch has written since, named by what it is and its id.

**Context**:
A bounded context: a **Scope** over the one **Memory** under which use cases save and remove their own entities and
read every other one (`ContextScopes`).
_Avoid_: Module, subdomain, separate memory

**Question**:
A **Query**, answered by itself or its **Warp**, or a stream of **Entities**, asked through a **Branch** and remembered
with its answer and the entities it read, so the commit asks it again
([ADR-0004](docs/adr/0004-commit-protects-query-decisions-by-answer-comparison.md),
[ADR-0039](docs/adr/0039-a-query-its-warp-answers-is-a-question-too.md)).

**Changed answer**:
A **Question** whose answer differs at commit, named by its query as the query prints.

**Revision**:
Stands for everything stored of one **Entity** (`Revision<Post>` for all posts), written anew by every commit that
writes one; a **Question** is asked again where a revision of its entities moved
([ADR-0038](docs/adr/0038-a-decision-rests-on-the-revisions-of-its-entities.md)).

**Commit count**:
How many commits have written one seldom written **Entity**, raised by its store as each of them writes it (`ICommitCounts`)
([ADR-0071](docs/adr/0071-a-commit-counts-the-commits-of-each-entity.md)).
_Avoid_: Counter, version of the whole

**Absent**:
An id a branch read as empty, remembered so that an entity arriving under it makes the commit **Stale**.
_Avoid_: Missing, empty, not found (NotFound is a read's answer)

**Query**:
A question asked of a **Memory**, carrying its own implementation. The entities it reads are noted
each time it answers.

**Aggregate**:
A **Query** returning many results.

**Projection**:
A **Query** returning one computed result.
_Avoid_: View

**Hot entity**:
An **Entity** many writers decide on at once, so all but one are **Stale**. A vote, like or stock movement is an
**Entity** of its own, and its count is a **Projection**, `CountQuery`, answered through a **Warp**.

**Warp**:
A backend-specific implementation of a **Query**, chosen at composition, which reaches the same answer by a shorter way
and narrows every entity it reads by the **Scopes** it is handed. A **Query** it answers in a **Branch** is a
**Question**.
_Avoid_: Override, Boost, Speedup

**Terms**:
The values a **Query** asks with, as a record nested in it, handed to the **Warp** made for them. A **Query** that asks
with no values has the `NoTerms` of its name ([ADR-0088](docs/adr/0088-a-query-without-values-names-itself.md)). A
**Query** that no **Warp** answers has none
([ADR-0046](docs/adr/0046-a-warp-is-made-for-the-terms-of-its-query.md)), and those of `CountQuery` stand outside it, for
one **Warp** counts every **Entity** ([ADR-0082](docs/adr/0082-a-count-needs-no-warp-of-its-own.md)).
_Avoid_: Parameters, Arguments, Wish (the request of a use case)

**Scope**:
The rule deciding which entities of a **Memory** and its **Warps** are visible, writable and deletable, such as those of
the signed-in user (`memory.Scoped(scopes)`). An entity no **Scope** covers is visible, and a scoped **Branch** refuses
every change to it.

**Narrowing**:
How far a **Scope** narrows the reads of a **Warp**: by a **Condition**, or not at all (`ScopeNarrowing<T>`,
[ADR-0081](docs/adr/0081-a-scope-says-how-far-it-narrows.md)).
