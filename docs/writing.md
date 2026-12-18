# Writing

These rules hold for every text of the repo: doc comments, commit messages, issues, pull requests, ADRs, the README
and every entry in a standing document. `scripts/prose-check` and the analyzer APIA4008 hold the build
to the forms and the limits.

## Sentences

- A sentence carries one statement and twenty-five words at most.
- A sentence states a fact in the affirmative. The forms "X, not Y", "X rather than Y" and "X statt Y" are out. Where
  the excluded half carries information, it is a fact of its own. A quotation keeps its source's words.
- A sentence gives what was asked. A claim about the care behind it, such as "really solved" or "checked twice", goes.
- The simple word wins: "is", "has", "reads", "gives" before "states", "carries", "stands", "hands".
- An example takes the place of an explanation.
- "We" are the reader and the writer, side by side at one keyboard. We build the app of Ada and Bob, and we use Apia for
  it: "We swap the storage in one line." A doc comment describes its object.
- What the technology does, it does itself, above all where it takes time: "A count of them all takes 6.4 s."
- A new word comes behind the wish it answers: "If we want to ask for a bunch of entities, we create an aggregate" stands
  where "An aggregate gives many results" stood.
- A reason says what we want or do not want, and names the case: "We do not want a change to get lost if two people save at once." It stands
  where "A change is never lost" stood. This holds for every `## Why` and for each reason in the README.
- A special case stands in its ADR. Every other text links there.
- The reader is new to the library. A text uses the words of `CONTEXT.md` and explains every other one.

## Forms

| Text | Blocks | Limit |
| --- | --- | --- |
| Doc comment | one sentence | 25 words |
| Commit message | the title of its pull request: an order that begins with its verb, with what it changes and what that reaches | 15 words |
| Issue title | an order that begins with its verb | 15 words |
| Issue | Situation, `## Why`, `## Wish`, `## Done when` | 150 words |
| Pull request title | an order that begins with its verb, with what it changes and what that reaches | 15 words |
| Pull request | `## What`, `## Why`, `## Verified` | 120 words |
| ADR | `## Decision`, `## Why`, `## Consequences`, `## Rejected` | 250 words |
| README section | a user story, text, code, a link to the ADR | 4 sentences in a row, 72 characters in a line of code |
| Entry in a standing document | | 2 sentences |
| Entry in `templates/apia/AGENTS.md` | a question or a rule, a table or code where one helps | 2 sentences |

Code blocks, tables and links count for nothing. An ADR that describes a format on disk or a measurement keeps that
in a block `## Format` or `## Measured`, which is free of the limit.

## Doc comment

- A doc comment is one sentence. It says what the object is, in the words of its name.
- It adds one behaviour at most: the one a caller would expect otherwise.
- It leaves the parameters out, for the signature shows them. "The given" stands once at most.
- It describes the object from outside. What runs inside it and who uses it stay out.
- A method that gives something back is documented as that thing: "The result of the given warp, or None where its
  terms differ."

| Object | Before | After |
| --- | --- | --- |
| `TermedProjectionQuery` | A projection query asked with the given terms, answering as the given function does and handing the terms to a warp made for them. | A projection query with terms, which answers by itself or through a warp made for the same terms. |
| `ScopedWarps` | The given warps, each handed the given scopes after the ones it is asked within; a query answers by itself where its warp asks for an entity whose scope states no condition. | Warps that answer within the given scopes; where a scope states no condition, the query answers. |
| `MemoryEnvelope` constructor | The memory that answers as the one the given function composes, once, when it is first asked. | A memory that the given function composes on first use. |
| `ScopedWarps.Answered` | The warp's results where it asked for no entity whose scope states no condition, else the query's. | The warp's results, or the query's where a scope states no condition. |

## Issue

The title is an order: it begins with a verb and names what is to be built or changed. The situation opens the body.
A statement leaves its reader guessing: "A read hands out its first entity before its last is read" may be today's
fault or the wish. An order is clear without opening the issue.

| Before | After |
| --- | --- |
| A new project starts with a use case, its tests and an AGENTS.md | Add a dotnet template that sets up a use case, its tests and an AGENTS.md |
| A warp reads posts past the scope of its memory | Narrow a warp by the scopes it is handed |

```markdown
A warp reads posts past the scope of its memory.

## Why

We do not want a reader to see the posts of other authors if a warp answers.

## Wish

A warp narrows by the scopes it is handed.

## Done when

- A scoped memory answers a warped query with its own posts alone.
- Ram, File and Postgres answer the same.
```

## Pull request

The title is an order, as the title of an issue is. It names what the change does and what that reaches, so its why
shows without opening it.

| Before | After |
| --- | --- |
| Every process over one Postgres database shares the width of a DatabaseGuard (#88) | Share a turn among all processes on a database, so they stay within its connections (#88) |

```markdown
## What

A warp narrows by the scopes it is handed.

## Why

We do not want a reader to see the posts of other authors if a warp answers (#151).

## Verified

- The whole suite ran against Postgres.
- `ScopedWarpsTests` failed against the old code.
```

## ADR

```markdown
# A warp says which scopes it bypasses

## Decision

A warp has `Bypasses(IScopes scopes)`. It answers true where the scopes cover an entity the warp reads past its
recall. The query then answers by itself.

## Why

We want the warp to say it, for the warp alone knows what it reads.

## Consequences

- A query carries its implementation alone.
- `IScopes` has one method, `Scope<T>()`.

## Rejected

- The warp lists what it reads: the list travelled through every object.
- A source generator: every query partial, one more project.
```

## AGENTS.md of the template

`templates/apia/AGENTS.md` goes into the projects of others. It is the one place where advice for their agents is
collected. An entry stands there when all of this holds:

- A language model made the mistake, in a probe or at work. The pull request that adds the entry names it.
- The build leaves it open. A warning comes once the model is written, and a missing name leaves out its namespace.

What the build can say by itself is a rule in `Apia.Modelling`, for a rule reaches a project with every update of the
package. `AGENTS.md` is a copy from the day the project began.

## README

- The README sells and teaches. From top to bottom it tells the story of one small application: a use case that
  reads, a memory, a use case that writes, a test and another backend. Then come queries, a warp and a scope.
  Reference follows below a line.
- Each step extends the step before, and its heading carries no number. The page leaves its own build unsaid.
- A step opens with its user story, one line for the user and one for the developer: "As a user, I want to post."
- A word is explained where it first stands: a `Wish`, a recall, a branch.
- Reading comes ahead of writing.
- A section shows its design in code, and a picture of its concept stands ahead of the code. The text
  around the code says what the reader gains.
- It praises what the library does and may show another way of working beside it. No specific backend is judged.
- A heading says the point of its section: "A warp makes a query fast".
- A picture is an SVG in `docs/images`, animated by CSS alone, for GitHub runs no script in it. Violet is the business
  logic, teal the use case and its memory, orange the storage; data is a light dot, and an orange diamond of
  storage technology carries it until the memory. A storage that is replaced is a muted orange, and a picture
  says storage where the text says backend. A use case that is broken is grey and cracked.
- One or two sentences below a picture say what it shows.
- A picture of a flow or a composition draws the object that a helper such as `AsRecall` wraps, in the helper's place.
- Numbers tell the reader what they gain: an app of a typical size stands ahead of a measurement. What is calculated
  says so in the picture, with its assumptions. The words are plain, for readers of English as a second language.
- A number in a picture carries its unit: `2,600 saves/s`, and a time a stopwatch ahead of it: `⏱️ 2 s`.
- Code in a text follows the layout of the code (`claude.md`, Layout): a `)` level with the line that opened its
  pair, and a line for each step.
- Code in the README reads on a phone: a line holds 72 characters at most, a conditional breaks at `?` and `:`, and
  a comment says what each step is for: "We set up a memory in files, in this folder."

```markdown
## A warp makes a query fast

Some questions deserve one SQL statement. A warp is that shortcut: it answers a query faster than the query answers
itself.

(code)

Details: [ADR-0046](docs/adr/0046-a-warp-is-made-for-the-terms-of-its-query.md).
```
