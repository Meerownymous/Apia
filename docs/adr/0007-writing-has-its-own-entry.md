---
status: accepted
---

# Writing has its own entry

Amended by [ADR-0050](0050-a-memory-memorizes-through-new-branches.md): the entry is `IMemorizing`.

## Decision

We compose the memory once, and it has two sides. The recall reads. The entry starts a unit of work that writes. A use
case that writes gets the entry, and reads through the recall of its branch. That recall can't open another unit of
work. A use case that only reads gets the recall, which has no way to write.

## Why

Before, a use case could read through the memory, decide, and then write through a branch. The commit couldn't protect
that decision. LLMs tend to write exactly this code. Now even naive code reads through the branch.

## Consequences

- You can tell from the dependencies of a use case whether it writes.
- There are no nested branches anymore.
- Use cases and queries are written against `IRecall`.
- `IMemory` has both sides over one set of stores. What you commit through the entry is visible through the recall.
- A reflection test makes sure that a recall offers no unit of work and a branch offers no memory.

## Rejected

- A documented rule that only reads through a branch are protected: everyone who writes a use case would have to know
  it.
