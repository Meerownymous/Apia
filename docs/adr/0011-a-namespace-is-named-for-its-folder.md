---
status: accepted
---

# A namespace is named for its folder

Each file declares the namespace its folder spells, so a type's namespace leads to its file: `Apia`
(holding `None`), `Apia.Composition`, `Apia.Identity`, `Apia.Memory`, `Apia.Memory.Branch`,
`Apia.Memory.Branch.Commit`, `Apia.Memory.Store`, `Apia.Memory.Vault`, `Apia.Query`, `Apia.Scope`,
`Apia.Seeding`.

A folder under a published root carries a name that no type reaches unqualified, in this repo or in a
consumer's file, the BCL's names first.

In `examples`, the folder of a domain entity is named in the plural, `Timelines` for `Timeline`: a namespace
`Timeline` would hide the record. A use case stands in a folder of its own name there: the name then means the
namespace inside its entity's folder, where use cases stay apart from one another. Its tests stand with the entity,
where the name reaches the class.

## Why

C# name lookup walks the enclosing namespaces from the innermost outwards and considers each one's
members before the compilation unit's using directives. A folder named `Assembly` made `Apia.Assembly`,
which shadows `System.Reflection.Assembly` in every file under `Apia` (CS0118), and
`using Assembly = System.Reflection.Assembly;` leaves the error standing. The folder is `Composition`.

## Consequences

- A consumer names `Apia.Composition`, `Apia.Identity`, `Apia.Memory` and `Apia.Query`. A store or vault
  implementer names `Apia.Memory.Store` or `Apia.Memory.Vault`.
- Moving a type to another folder breaks a consumer's using block.
