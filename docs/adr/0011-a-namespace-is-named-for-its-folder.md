---
status: accepted
---

# A namespace is named for its folder

## Decision

Each file declares the namespace its folder spells. So the namespace of a class leads to its file.

```
Apia                      (with None and the smarts)
Apia.Identity
Apia.Indexes
Apia.Query
Apia.Sources
Apia.Memory
Apia.Memory.Blobs
Apia.Memory.Blueprint
Apia.Memory.Branch        (with Commit, Counts, Questions and Revisions)
Apia.Memory.Entities
Apia.Memory.Scope
Apia.Memory.Store
```

A folder is named for what its classes belong to. A folder under a published root has a name that no class,
record or interface is reached by unqualified. That holds for this repo, a consumer's file and the BCL.

In `examples`, the folder of a domain entity is plural: `Timelines` for `Timeline`. A namespace `Timeline` would
hide the record. The folder of a use case is named for what it does: `Posts/Tagging` for `PostTagging`.

## Why

C# looks a name up from the innermost namespace outwards, ahead of the using directives. A folder `Assembly` made
`Apia.Assembly`. It hid `System.Reflection.Assembly` in every file under `Apia` (CS0118). A using alias leaves the
error in place.

## Consequences

- A consumer names `Apia.Memory.Blueprint`, `Apia.Identity`, `Apia.Memory` and `Apia.Query`.
- An implementer of a store or of entities names `Apia.Memory.Store` or `Apia.Memory.Entities`.
- A class moved to another folder breaks a consumer's using block.
