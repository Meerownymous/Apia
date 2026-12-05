---
status: accepted
---

# Writing has its own entry

The memory is composed once and handed out as two sides: the recall, which reads, and the entry writing starts at. A writing use case receives the entry and reads through the recall its branch exposes, which opens no further unit of work. A reading use case receives the recall, which cannot write.

## Why

When the memory handed out branches, a use case could read through the plain memory, decide, and write through a branch, and the commit could not protect that decision. LLMs write that code most naturally. Now naive code reads through the branch by construction.

## Considered Options

- A documented rule that branch reads are protected and memory reads unprotected — the use-case author would have to know it.

## Consequences

- A use case's dependencies state whether it writes.
- Nested branches disappear.
- Use cases and queries are written against `IRecall`. `IMemory` holds both sides over one set of stores, so a commit through the entry is visible through the recall.
- A reflection test over the published assemblies keeps recalls free of units of work and branches free of memories.
