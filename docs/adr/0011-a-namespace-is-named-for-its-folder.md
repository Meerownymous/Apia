---
status: accepted
---

# A namespace is named for its folder

Each file declares the namespace its folder spells, so a type's namespace leads to its file: `Apia`
(holding `None`), `Apia.Identity`, `Apia.Query`, `Apia.Memory`, `Apia.Memory.Blobs`, `Apia.Memory.Blueprints`,
`Apia.Memory.Branch` with its `Commit`, `Questions` and `Revisions`, `Apia.Memory.Entities`, `Apia.Memory.Scope`,
`Apia.Memory.Store`.

A folder is named for what its classes belong to.

A folder under a published root carries a name that no type reaches unqualified, in this repo or in a
consumer's file, the BCL's names first.

In `examples`, the folder of a domain entity is named in the plural, `Timelines` for `Timeline`: a namespace
`Timeline` would hide the record. A use case's folder there is named for what it does, `Posts/Tagging` for
`PostTagging`, which leaves the class's name free.

## Why

C# name lookup walks the enclosing namespaces from the innermost outwards and considers each one's
members before the compilation unit's using directives. A folder named `Assembly` made `Apia.Assembly`,
which shadows `System.Reflection.Assembly` in every file under `Apia` (CS0118), and
`using Assembly = System.Reflection.Assembly;` leaves the error standing.

## Consequences

- A consumer names `Apia.Memory.Blueprints`, `Apia.Identity`, `Apia.Memory` and `Apia.Query`. A store or entities
  implementer names `Apia.Memory.Store` or `Apia.Memory.Entities`.
- Moving a type to another folder breaks a consumer's using block.
