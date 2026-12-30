# Writing

The general rules for every text live in `docs/writing.md` of the maintainer's Home repo, which is private. This file
contains the forms and the limits that Apia's checks apply to a text, and what Apia adds. `scripts/prose-check`, the
workflow `prose` and the analyzer
[SNIP4008_OneSentenceComment](https://github.com/Meerownymous/Snippers/blob/main/docs/rules/SNIP4008_OneSentenceComment.md)
check them.

For each commit in a pull request, the workflow checks the title with `prose-check commit`. It doesn't check the commits
of the base.

## Sentences

- A sentence makes one statement and has twenty-five words at most.
- "We" are the reader and the writer, side by side at one keyboard. We build the app of Ada and Bob, and we use Apia
  for it: "We swap the storage in one line."

## Forms

| Text | Blocks | Limit |
| --- | --- | --- |
| Doc comment | one statement, a fragment is enough | 25 words, mostly under 12 |
| Commit message | an order that begins with its verb | 20 words |
| Issue title | an order that begins with its verb | 15 words |
| Issue | `## Goal`, `## Why` in relation to the goal, `## Today`, `## Done when` | 150 words |
| Pull request title | an order that begins with its verb, with what it changes and what we get from it | 15 words |
| Pull request | `## Goal`, `## What`, `## Why` in relation to the goal, `## Verified` | 150 words |
| ADR | `## Decision`, `## Why`, `## Consequences`, `## Rejected` | 250 words |
| README section | a user story, text, code, and a link to the ADR if there is a special decision behind it | 4 sentences in a row, 72 characters in a line of code |
| Entry in a standing document | | 2 sentences |
| Entry in `templates/apia/AGENTS.md` | a question or a rule, with a table or code if it helps | 2 sentences |

Code blocks, tables and links don't count. If an ADR describes a format on disk or a measurement, that goes into a block
`## Format` or `## Measured`, which has no limit.

An issue and a pull request start with `## Goal`, which says what we have reached when they are done. If an issue is
part of work across several repos, it names the goal they share.

## Doc comment

A doc comment tells a developer who is new to Apia what the object does by itself. They only see its name and the
comment. If they need the code to understand the comment, it isn't finished.

We look at the object from outside, as its caller does. How it works inside stays in the code. The test: the comment is
still true if we rewrite the body.

The comment only talks about the object itself. It never says where the object is used, who calls it, or what comes
before or after. The test: the comment is still true and complete if we move the object to another project.

- A name that explains itself needs no comment, unless the build requires one (SNIP1014_PublicDocumentation,
  SNIP1015_MemberDocumentation).
- We take the shape for the kind of object from the table, and fill it with words of `GLOSSARY.md` or everyday words.
- We leave out what a reader expects anyway. We only mention a behaviour if they would assume a different one.
- Short is more important than grammar: a fragment is enough, and we drop articles if the meaning stays clear.
- A comment makes one statement in 25 words at most, and most need fewer than twelve. A second fact goes into a `//`
  line below.
- It leaves out the parameters, because the signature shows them. It uses "the given" once at most.

| Kind | Example |
| --- | --- |
| Class or interface | Commit into stores, Stale if a store refuses the write. |
| Decorator | Branch that remembers each entity read by id. |
| Envelope | Projection query that behaves as the given one. |
| Constructor | Memory, composed by the function on first use. |
| Made of functions | Store made of functions. |
| Query | Every post of a user. |
| Fact, `bool` | Whether the exception comes from a lost connection to the database. |
| Method with a result | Entity with this id, or NotFound. |
| Method without a result | Removes raw data no blob needs. |
| Class of tests | Several tasks use one branch at the same time. |

If you see one of these signs, only the writer understands the comment:

| Sign | Before | After |
| --- | --- | --- |
| the place where the object is used | A recall that notes each question, so that a commit can ask it again. | Recall that notes each question with its answer. |
| the inner workings | Query that reads from a recall decorated by the function. | Query asked of a decorated recall. |
| something nobody doubts | Whether every backend can store the text and give it back unchanged. | Whether every backend can store the text. |
| a semicolon, which hides a second sentence | …the same in whatever order they come; it prints as that query does. | …in any order. |
| a word that only the code explains | A query for the fingerprint of the given query's results. | One number that stands for all results of a query. |
| a thing named by what it does | What came of each member. | Outcome of each member. |
| "that", "one" or "it" with two possible meanings | The equality a class defines; one it inherits leaves it false. | Whether a class has its own Equals. |
| "where" for a condition | NotFound where no entity has it. | Entity, or NotFound. |
| a verb that does not fit the thing: a class answers, holds, stands, hands | A store that answers as the given functions do. | Store made of functions. |

## AGENTS.md of the template

`templates/apia/AGENTS.md` goes into other people's projects. It is the only place where we collect advice for their
agents. An entry belongs there only if both of these are true:

- A language model really made the mistake, in an experiment or at work. The pull request that adds the entry names the
  mistake.
- The build doesn't solve it. A warning only comes after the model is written, and an error about a missing name doesn't
  say which namespace it is in.

If the build can say it by itself, it becomes a rule in `Apia.Modelling`. A project gets new rules with every update of
the package. `AGENTS.md` is a copy from the day the project started.

## README

- The README tells its story in this order: a use case that reads, a memory, a use case that writes, a test and another
  backend. After that come queries, a warp and a scope.
- It praises what the library does, and may show another way of working next to it. It never judges a specific backend.
- In a picture, the business logic is violet, the use case and its memory are teal, and the storage is orange.
- Data is a light dot. An orange diamond stands for storage technology and carries the dot as far as the memory.
- A storage that gets replaced is a muted orange. A picture says "storage" where the text says "backend".
- A use case that is broken is grey and cracked.
- If a helper such as `AsRecall` wraps an object, a picture of a flow or a composition shows the object in place of the
  helper.
- Code in a text follows the layout that SNIP2001 to SNIP2008 check ([design-rules.md](design-rules.md#layout)).
