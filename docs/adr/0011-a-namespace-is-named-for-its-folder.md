---
status: accepted
---

# A namespace is named after its folder

## Decision

Each file declares the namespace that matches its folder. So the namespace of a class leads you to its file.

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

A folder is named after what its classes belong to. A folder under a published root never has the name of a class,
record or interface that code uses without its namespace. That includes the types of this repo, of a consumer and of the
BCL.

In `examples`, the folder of a domain entity is plural: `Timelines` for `Timeline`. A namespace `Timeline` would hide
the record. The folder of a use case is named after what it does: `Posts/Tagging` for `PostTagging`.

## Why

C# looks for a name from the innermost namespace outwards, before it looks at the using directives. A folder `Assembly`
created `Apia.Assembly`. It hid `System.Reflection.Assembly` in every file under `Apia` (CS0118). A using alias doesn't
fix the error.

## Consequences

- A consumer uses `Apia.Memory.Blueprint`, `Apia.Identity`, `Apia.Memory` and `Apia.Query`.
- If you implement a store or entities, you use `Apia.Memory.Store` or `Apia.Memory.Entities`.
- If we move a class to another folder, the using directives of a consumer break.
