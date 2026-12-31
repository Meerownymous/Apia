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
| `CommittedBranch<Success>`, with a reason | commits, and passes the value on or answers `Conflict` |

`Conflict` comes from Eluvion. If the use case has other refusals, `CraftOrElse` puts it beside them:

```csharp
.CraftOrElse(
    new CommittedBranch<Success>(branch),
    _ => new Conflict("The post changed in the meantime.")
)
```

## Why

Every app with both libraries needs these steps. Neither library may reference the other: Apia also serves use cases
without Eluvion, and Eluvion works with any storage.

Apia is the border of the storage, so `Stale` may name what others changed. But no internal data may leave a use case.
In this package a commit becomes the outcome of a use case, so `CommittedBranch` turns `Stale` into `Conflict` here.
Only the use case knows the words for its caller, so it gives the reason.

## Consequences

- `Apia` and its backends know nothing of Eluvion or of `Conflict`.
- The package needs Eluvion 0.4.0 or later, the first version with `Conflict`.
- An app without Eluvion declares its own refusal, just like its own `IUseCase`.
- A new step comes in when a second use case of any domain needs it.

## Rejected

- A refusal in Apia: a memory doesn't decide what the caller of a use case learns.
- A `CommittedBranch` for each number of refusals: `CraftOrElse` already serves up to eight cases.
- The steps in Apia: every app would depend on a version of Eluvion.
- The steps in Eluvion: every use case would depend on a version of Apia.
- Steps that read: whether a missing entity is a refusal depends on the use case.
