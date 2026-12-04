---
status: accepted
---

# A namespace is named for its folder

The folders under `src/Apia` group the model the way it thinks: a branch hangs off a memory, so a
branch's types live in `Memory/Branch`. All 55 files declared `namespace Apia` all the same, so the
layout told a reader where a type sits while the namespace stayed silent.

Each file now declares the namespace its folder spells, so a type's namespace leads to its file:

| Namespace | What lives there |
| --- | --- |
| `Apia` | `None` |
| `Apia.Composition` | the `With` smarts and the decorators they construct |
| `Apia.Identity` | `IIdentity`, `IIdentities` and their root |
| `Apia.Memory` | `IMemory`, `IRecall`, `ComposedRecall` |
| `Apia.Memory.Branch` | the branch, its stagings and its overlay |
| `Apia.Memory.Branch.Commit` | the commit step, the staged changes and the outcomes |
| `Apia.Memory.Store` | the store, its guards and what a read answers |
| `Apia.Memory.Vault` | the vault |
| `Apia.Query` | queries and overrides |
| `Apia.Scope` | scopes |

## A folder name reaches every file under the root

The composition folder was called `Assembly` first, which makes the namespace `Apia.Assembly`. That
namespace shadows `System.Reflection.Assembly` in every file under `Apia`, and the surface tests use
that type to walk the assemblies the library publishes:

```csharp
public sealed class ApiaAssemblies : TheoryData<Assembly>
// CS0118: 'Assembly' is a namespace but is used like a type
```

A using alias reads like the answer:

```csharp
using Assembly = System.Reflection.Assembly;
// CS0118 stands
```

C# name lookup walks the enclosing namespace declarations from the innermost outwards, and the members
of each one are considered before the using directives of the compilation unit. A file in
`Apia.Tests.Query` therefore finds the namespace `Apia.Assembly` while the alias waits at the outermost
level, where lookup arrives last. Writing `System.Reflection.Assembly` out at each site compiles, and
the folder name is the cheaper thing to change: the folder is `Composition`, the word the doc comments
and the design rules already use for building out of decorators.

So a folder under a published root carries a name that no type reaches unqualified, in this repo or in
a consumer's file — the BCL's own names first of all. `Composition`, `Identity`, `Memory`, `Branch`,
`Commit`, `Store`, `Vault`, `Query` and `Scope` are all clear of one.

## Considered Options

- **One namespace for the whole library.** Rejected: the folders then carry the whole model and the
  namespace repeats `Apia` 55 times, which is the state this ADR leaves behind.
- **`using Assembly = System.Reflection.Assembly;` in the files that need the type.** Rejected: the
  shadowing wins, for the reason above. The alias compiles and changes nothing.
- **`System.Reflection.Assembly` written out at each site.** Rejected: every later file that needs the
  type pays the same qualification, and a reader meets a fully qualified BCL name where `Assembly`
  would do.

## Consequences

`using Apia;` alone no longer reaches the library. A consumer composing a memory names
`Apia.Composition`, `Apia.Identity`, `Apia.Memory` and `Apia.Query`; one implementing a store or a
vault names `Apia.Memory.Store` or `Apia.Memory.Vault`. The change itself touched 104 files and added
244 such lines.

Moving a type from one folder to another is now a breaking change for a consumer's using block, where
it used to pass unnoticed.
