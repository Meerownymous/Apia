---
status: accepted
---

# Writing has its own entry

The memory used to hand out branches. A writing use case could therefore read through the plain
memory, decide, and write through a branch. A commit cannot protect such a decision, and it is the code
an LLM writes most naturally: plausible, compiling, green, and wrong. We decided that the memory no longer
hands a use case branches. It is composed once and handed out as its two sides: the recall it gives
back, and the entry writing starts at. A use case that writes receives that entry and reads through the
recall its branch exposes, which opens no further unit of work. A use case that only reads receives the
recall, which cannot write. Naive code then reads through the branch by construction, and no rule about
which read path protects has to be known.

## Considered Options

- **Name it as a rule that reads through the branch are protected and reads through the memory are
  not.** Rejected: the difference was a side effect of the implementation, and a rule that has to be known
  is exactly the Apia knowledge a use-case author should not need.

## Consequences

A use case states by its dependencies whether it writes. Nested branches, which nobody had given a
meaning, disappear. A use case and a query are written against `IRecall`; `IMemory` holds both sides
over one set of stores, so a commit through the write entry is visible through the recall. A reflection
test over the published assemblies holds the sides apart: no recall hands out a unit of work, and no
branch hands out a memory.
