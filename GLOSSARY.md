# Apia

Apia implements the **External Memory Pattern**: all state of an application goes through one **Memory**, and use cases
only model the domain. Every **Backend** behaves the same. So an application can start in RAM and move to files and a
database by composing its memory anew. As it grows, it replaces parts at **Seams**. One memory, one transaction.

## Language

**Entity**:
Anything that a **Memory** stores, identified by a Guid.
_Avoid_: Record, document, item, content

**Blob**:
An **Entity** of opaque raw data of any size. An app saves it with `SaveBlob` and reads it as a stream
(`RawData`), and a **Memory** writes it to its **Contents** (`WriteTo`). It is a separate entity, and others refer to it
by its id.
_Avoid_: Attachment, streamable, asset, file, binary

**Contents**:
The place where the raw data of **Blobs** is stored (`IContents`). A **Memory** has its own, and a `BlobFeature` may
name others, such as `S3Contents` or `AzureContents`.
_Avoid_: Blob store, bucket

**Piece**:
A part of the raw data of a **Blob**, saved before the rest is there (`PartialContent`). A new blob is only found once
every byte is there, and until then it is incomplete (`Incomplete<Guid>`). `MissingBytesQuery` names the bytes that are
still to be saved.
_Avoid_: Upload, part, chunk, block

**Transfer**:
The direct way of raw data between a browser and S3 or Azure (`S3Transfer`, `AzureTransfer`). The browser sends a file
to a URL, and the app saves it as the raw data of a **Blob**.
_Avoid_: Upload, download, presigned URL

**Blueprint**:
The plan of a **Memory**: each **Entity** with its id, its **Indexes** and its **Features** (`IBlueprint`,
`EntityBlueprint<T>`). Every **Backend** builds its memory from the same blueprints.
_Avoid_: Mapping, schema, registration, model, setup, configuration

**Feature**:
Something a **Memory** does for an **Entity** besides storing it (`IFeature`): `BlobFeature` keeps its blobs,
`SeldomWrittenFeature` remembers a read of all its entities.
_Avoid_: Plugin, extension, capability

**Index**:
One member of an **Entity**, or several together, that a **Memory** uses to find the entities with given values. The id
is an index too. An index only changes how fast a **Memory** answers.
_Avoid_: Lookup, key

**Memory**:
The one object that all state of an application goes through. You use it as a **Recall** or as a **Memorizing**
(`IMemory`; `RamMemory`, `FileMemory`, `PostgresMemory`).
_Avoid_: Repository, context, store

**Theory memory**:
A **Backend** at one location, such as a directory or a database schema, where a test turns a **Blueprint** into a
**Memory** (`ITheoryMemory`, in `Apia.Test.Shared`).
_Avoid_: Storage, storage technique, provider

**Scenario**:
Entities to start from, made of **Plantable entities** and smaller scenarios, planted into a **Memory** in one
**Commit**.
_Avoid_: Fixture, priming, test data

**Plantable entity**:
One **Entity** of a **Scenario** (`PlantableEntity`).
_Avoid_: Seed

**Belonging**:
Entities that are planted along with another **Entity** and built from it: the posts of a timeline take its id.

**Recall**:
The side of a **Memory** to read from: it answers a **Query** and reads **Entities**. Use cases that read get it from
the memory, and those that write get it from a **Branch** ([ADR-0007](docs/adr/0007-writing-has-its-own-entry.md)).
_Avoid_: Reader, read model, read side, query side

**Backend**:
The medium where a **Memory** keeps its entities: process, disk or database. Backends differ in speed, durability and
scale.
_Avoid_: Provider, adapter, storage technique

**Seam**:
A place beneath the **Memory** where you can replace a part with a specialised one: the **Backend**, a **Store**, a
**Query** through a **Warp**, the **Scope**.
_Avoid_: Theme, hook, plug-in point

**Entities**:
Read access to everything a **Memory** keeps of one **Entity**. The store keeps the data, and the entities ask the
store. A read of several entities returns them in ascending order of their ids, on every backend.
_Avoid_: Vault, repository

**Condition**:
A rule that picks the entities a read returns: `post.AuthorId == author`. Every backend gives the same answer to a
condition in Apia's **Condition language**. An entity that allows **Unwarped filtering** answers every other condition
too.
_Avoid_: Predicate, filter, expression, where clause

**Unwarped filtering**:
The backend narrows a read by the part of a **Condition** in the **Condition language**, and the app checks the rest. An
entity allows this in its **Blueprint**: `.AllowingUnwarpedFiltering()`.
_Avoid_: Sifting, in-memory filtering

**Store**:
The persistence of one **Entity** in one backend. It commits in the one transaction of its memory.

**Change set**:
The changes of several **Stores** that are staged together and written as one: the files of a directory
(`IFileChangeSet`), the writings in the process (`IWritingChangeSet`) or a Marten session (`IDocumentSession`).
_Avoid_: Target, staged files, staged writings

**Added store**:
A **Store** that an application adds for one **Entity**. It stages in the **Change set** of its memory
(`IChangeStagingStores`).
_Avoid_: Specialised store, targeted store, change set store

**Branch**:
A unit of work, and the way to write. Reads through a branch see its staged changes, and a commit makes them real.
`IMemorizing` gives you a new branch.

**Memorizing**:
The side of a **Memory** that takes changes: it gives you a new **Branch** for each unit of work (`IMemorizing`).
_Avoid_: Branches, entry, writing

**Turn**:
The right of one piece of work to use the stores of a memory. The medium limits how many pieces of work have a turn at
once, counted across all memories on one process, directory or database (`IGuard`; `ProcessGuard`, `DirectoryGuard`,
`SharedDirectoryGuard`, `DatabaseGuard`, `SharedProcessGuard`, `PublicationAwaitingGuard`, `JoinedGuard`, `LambdaGuard`,
`LambdaPairGuard`). Every read sees a commit completely or not at all
([ADR-0012](docs/adr/0012-a-read-waits-for-a-publication.md),
[ADR-0017](docs/adr/0017-a-postgres-memory-commits-as-widely-as-its-pool-carries.md)).

**Commit**:
The step that writes everything in a branch, or nothing (`ICommit`). Each **Backend** has its own way to make the
comparison and the write one step. If two commits race for one entity, one commits and the other is **Stale**.

**Stale**:
The outcome of a commit whose reads are out of date. It names each **Changed** entity and each **Changed answer**. The
use case decides what happens next, and Apia never repeats a branch.

**Changed**:
An entity that a branch read and another branch has written since. It is named by its type and its id.

**Context**:
A bounded context: a **Scope** over the one **Memory**. Under it, use cases save and remove their own entities and can
read every other one (`ContextScopes`).
_Avoid_: Module, subdomain, separate memory

**Question**:
A **Query**, answered by itself or by its **Warp**, or a stream of **Entities**, asked through a **Branch**. The branch
remembers it with its answer and the entities it read, so that the commit can ask it again
([ADR-0004](docs/adr/0004-commit-protects-query-decisions-by-answer-comparison.md),
[ADR-0039](docs/adr/0039-a-query-its-warp-answers-is-a-question-too.md)).

**Changed answer**:
A **Question** that has a different answer at the commit. It is named by the text its query prints.

**Revision**:
Stands for everything stored of one **Entity**, such as `Revision<Post>` for all posts. Every commit that writes such an
entity writes the revision anew. A **Question** is asked again if a revision of its entities has changed
([ADR-0038](docs/adr/0038-a-decision-rests-on-the-revisions-of-its-entities.md)).

**Commit count**:
The number of commits that have written one seldom written **Entity** (`ICommitCounts`). Its store raises the number
with each commit that writes it ([ADR-0071](docs/adr/0071-a-commit-counts-the-commits-of-each-entity.md)).
_Avoid_: Counter, version of the whole

**Absent**:
An id that a branch read and found empty. The branch remembers it, so if an entity with this id is stored in the
meantime, the commit is **Stale**.
_Avoid_: Missing, empty, not found (NoSuch is a read's answer)

**Query**:
A question to a **Memory** that contains its own implementation. Each time it answers, the entities it reads are noted.

**Aggregate**:
A **Query** that returns many results.

**Projection**:
A **Query** that returns one computed result.
_Avoid_: View

**Hot entity**:
An **Entity** that many writers decide on at once, so all but one are **Stale**. To avoid this, each vote, like or stock
movement is a separate **Entity**. Their count is a **Projection**, `CountQuery`, answered through a **Warp**.

**Warp**:
A backend-specific implementation of a **Query**, chosen at composition. It gets to the same answer in a shorter way,
and narrows every entity it reads by the **Scopes** it is given. If it answers a **Query** in a **Branch**, that query
is a **Question**.
_Avoid_: Override, Boost, Speedup

**Terms**:
The values a **Query** asks with, as a record nested in the query. The **Warp** made for these terms receives them. A
**Query** that asks with no values has the `NoTerms` of its name
([ADR-0088](docs/adr/0088-a-query-without-values-names-itself.md)). A **Query** that no **Warp** answers has none
([ADR-0046](docs/adr/0046-a-warp-is-made-for-the-terms-of-its-query.md)), and those of `CountQuery` and
`NewestByKeyQuery` are declared outside them, because one **Warp** answers for every **Entity**
([ADR-0082](docs/adr/0082-a-count-needs-no-warp-of-its-own.md),
[ADR-0093](docs/adr/0093-the-newest-of-each-key-needs-no-warp-of-its-own.md)).
_Avoid_: Parameters, Arguments, Wish (the request of a use case)

**Scope**:
The rule that decides which entities of a **Memory** and its **Warps** are visible, writable and deletable, such as
those of the signed-in user (`memory.Scoped(scopes)`). An entity that no **Scope** covers is visible, but a scoped
**Branch** refuses every change to it.

**Narrowing**:
How far a **Scope** narrows the reads of a **Warp**: by a **Condition**, or not at all (`ScopeNarrowing<T>`,
[ADR-0081](docs/adr/0081-a-scope-says-how-far-it-narrows.md)).
