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
| Doc comment | one statement, a fragment is enough | 25 words, mostly under 12 |
| Commit message | an order that begins with its verb | 20 words |
| Issue title | an order that begins with its verb | 15 words |
| Issue | `## Goal`, `## Why` in relation to the goal, `## Today`, `## Done when` | 150 words |
| Pull request title | an order that begins with its verb, with what it changes and what that reaches | 15 words |
| Pull request | `## Goal`, `## What`, `## Why` in relation to the goal, `## Verified` | 120 words |
| ADR | `## Decision`, `## Why`, `## Consequences`, `## Rejected` | 250 words |
| README section | a user story, text, code, and a link to the ADR where a special decision stands behind it | 4 sentences in a row, 72 characters in a line of code |
| Entry in a standing document | | 2 sentences |
| Entry in `templates/apia/AGENTS.md` | a question or a rule, a table or code where one helps | 2 sentences |

Code blocks, tables and links count for nothing. An ADR that describes a format on disk or a measurement keeps that
in a block `## Format` or `## Measured`, which is free of the limit.

An issue and a pull request open with `## Goal`, which says what is reached once they are done.
An issue that is part of work across several repos names the goal they share.

## Doc comment

A doc comment tells a developer who is new to Apia what the object does by itself. They see its name and the comment,
and nothing else. A comment that needs the code to be understood is not done.

We look at the object from outside, as its caller does. How it works inside stays in the code. The test: the comment
stays true if we write the body anew.

The object stands alone in its comment. Where it is used, who calls it and what comes before or after stay out, in the
`//` line below too. The test: the comment stays true and complete if we take the object to another project.

- A private method carries no comment, for its name says it all. A reason no name can carry stands as a `//` line in its
  body.
- A public method has its comment on the interface alone. An extension method carries one of its own.
- Elsewhere a name that explains itself needs none, unless the build demands one (STRICT1014, STRICT1015).
- We take the shape for the kind of object from the table, and fill it with words of `GLOSSARY.md` or everyday words.
- What a reader expects anyway stays out. We name a behaviour only if they would assume another one.
- Short comes before grammar: a fragment is enough, and articles go if the meaning stays.
- It makes one statement in 25 words at most, and most need fewer than twelve. A second fact goes to a `//` line below.
- It leaves the parameters out, for the signature shows them. "The given" stands once at most.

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

These forms are signs of a comment that only its writer understands:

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
