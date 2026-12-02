---
status: accepted
---

# Writing has its own entry

The memory used to hand out branches. A writing use case could therefore read through the plain
memory, decide, and write through a branch. A commit cannot protect such a decision, and it is the code
an LLM writes most naturally: plausible, compiling, green, and wrong. We decided that the memory no longer
hands out branches. Writing starts at a separate entry, and the only memory a writing use case holds is
the one its branch exposes. A use case that only reads receives a memory that cannot write. Naive code
then reads through the branch by construction. No rule about which read path protects has to be known.

## Considered Options

- **Name it as a rule that reads through the branch are protected and reads through the memory are
  not.** Rejected: the difference was a side effect of the implementation, and a rule that has to be known
  is exactly the Apia knowledge a use-case author should not need.

## Consequences

A use case states by its dependencies whether it writes. Nested branches, which nobody had given a
meaning, disappear. Each backend's composition yields two objects, the reading memory and the write
entry, because a class implements at most one interface.
