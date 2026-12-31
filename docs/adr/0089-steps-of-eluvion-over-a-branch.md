---
status: accepted
---

# Steps of Eluvion over a branch come in a package of their own

## Decision

The package `Apia.Eluvion` contains the steps of [Eluvion](https://github.com/Meerownymous/Eluvion) that write through a
branch:

| Step | What it does |
| --- | --- |
| `InBranch<Post>` | stages an entity to be saved |
| `DeletionsInBranch<Post>` | stages entities to be deleted |
| `CommittedBranch<Posted>` | commits, and passes the value on or answers `Conflict` |

`CommittedBranch<Posted, NoSuchPost>` leaves room for a refusal of an earlier step. `Conflict` is an empty refusal of
this package.

## Why

Every app with both libraries needs these steps. Neither library may reference the other: Apia also serves use cases
without Eluvion, and Eluvion works with any storage.

Apia is the border of the storage, so `Stale` may name what others changed. But no internal data may leave a use case.
In this package a commit becomes the outcome of a use case, so `CommittedBranch` turns `Stale` into `Conflict` here.

## Consequences

- `Apia` and its backends know nothing of Eluvion or of `Conflict`.
- The package needs Eluvion 0.3.0 or later.
- An app without Eluvion declares its own refusal, just like its own `IUseCase`.
- `Conflict` is empty, so `snippers.exceptions` lists it for SNIP1008_EmptyObject.
- A new step comes in when a second use case of any domain needs it.

## Rejected

- `Conflict` in Apia: a memory doesn't decide what the caller of a use case learns.
- The steps in Apia: every app would depend on a version of Eluvion.
- The steps in Eluvion: every use case would depend on a version of Apia.
- The steps as an example to copy: a fix would reach no app.
- Steps that read, such as an entity by its id: whether a missing entity is a refusal or nothing depends on the use case.
