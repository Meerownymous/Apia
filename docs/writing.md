# Writing

The general rules for every text live in `docs/writing.md` of the maintainer's Home repo, which is private. This file
keeps the forms and the limits that Apia's checks hold a text to, and what Apia adds. `scripts/prose-check`, the
workflow `prose` and the analyzer [STRICT4008](https://github.com/Meerownymous/Strictify/blob/main/docs/rules/STRICT4008.md)
hold a text to them.

The workflow holds the title of each commit that a pull request brings with `prose-check commit`, and leaves
the commits of its base alone.

## Sentences

- A sentence carries one statement and twenty-five words at most.
- "We" are the reader and the writer, side by side at one keyboard. We build the app of Ada and Bob, and we use Apia
  for it: "We swap the storage in one line."

## Forms

| Text | Blocks | Limit |
| --- | --- | --- |
| Doc comment | one sentence | 25 words |
| Commit message | an order that begins with its verb | 20 words |
| Issue title | an order that begins with its verb | 15 words |
| Issue | `**Goal:** …`, `## Why` in relation to the goal, `## Today`, `## Done when` | 150 words |
| Pull request title | an order that begins with its verb, with what it changes and what that reaches | 15 words |
| Pull request | `## What`, `## Why`, `## Verified` | 120 words |
| ADR | `## Decision`, `## Why`, `## Consequences`, `## Rejected` | 250 words |
| README section | a user story, text, code, and a link to the ADR where a special decision stands behind it | 4 sentences in a row, 72 characters in a line of code |
| Entry in a standing document | | 2 sentences |
| Entry in `templates/apia/AGENTS.md` | a question or a rule, a table or code where one helps | 2 sentences |

Code blocks, tables and links count for nothing. An ADR that describes a format on disk or a measurement keeps that
in a block `## Format` or `## Measured`, which is free of the limit.

An issue opens with its goal, a line of its own, `**Goal:** …`, which says what is reached once the issue is done.
An issue that is part of work across several repos names the goal they share.

## Doc comment

- A doc comment is one sentence. It says what the object is, in the words of its name.
- It leaves the parameters out, for the signature shows them. "The given" stands once at most.

| Object | Before | After |
| --- | --- | --- |
| `TermedProjectionQuery` | A projection query asked with the given terms, answering as the given function does and handing the terms to a warp made for them. | A projection query with terms, which answers by itself or through a warp made for the same terms. |
| `MemoryEnvelope` constructor | The memory that answers as the one the given function composes, once, when it is first asked. | A memory that the given function composes on first use. |

## AGENTS.md of the template

`templates/apia/AGENTS.md` goes into the projects of others. It is the one place where advice for their agents is
collected. An entry stands there when all of this holds:

- A language model made the mistake, in a probe or at work. The pull request that adds the entry names it.
- The build leaves it open. A warning comes once the model is written, and a missing name leaves out its namespace.

What the build can say by itself is a rule in `Apia.Modelling`, for a rule reaches a project with every update of the
package. `AGENTS.md` is a copy from the day the project began.

## README

- The story of the README runs in this order: a use case that reads, a memory, a use case that writes, a test and
  another backend. Then come queries, a warp and a scope.
- It praises what the library does and may show another way of working beside it. No specific backend is judged.
- Violet is the business logic in a picture, teal the use case and its memory, orange the storage.
- Data is a light dot, and an orange diamond of storage technology carries it until the memory.
- A storage that is replaced is a muted orange, and a picture says storage where the text says backend.
- A use case that is broken is grey and cracked.
- A picture of a flow or a composition draws the object that a helper such as `AsRecall` wraps, in the helper's place.
- Code in a text follows the layout that STRICT2001 to STRICT2006 check ([design-rules.md](design-rules.md#layout)).
