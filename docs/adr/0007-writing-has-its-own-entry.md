---
status: accepted
---

# Writing has its own entry

Amended by [ADR-0050](0050-a-memory-memorizes-through-new-branches.md): the entry is `IMemorizing`.

## Decision

The memory is composed once and has two sides. The recall reads. The entry starts a writing. A writing use case gets
the entry and reads through the recall of its branch. That recall opens no further unit of work. A reading use case
gets the recall, which has no way to write.

## Why

Before, a use case could read through the memory, decide, and write through a branch. The commit could not protect
that decision. LLMs write such code most naturally. Now naive code reads through the branch.

## Consequences

- The dependencies of a use case show whether it writes.
- Nested branches are gone.
- Use cases and queries are written against `IRecall`.
- `IMemory` has both sides over one set of stores. A commit through the entry is visible through the recall.
- A reflection test keeps recalls free of units of work and branches free of memories.

## Rejected

- A documented rule that only branch reads are protected: the author of a use case would have to know it.
