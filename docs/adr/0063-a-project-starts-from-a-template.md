---
status: accepted
---

# A project starts from a template

## Decision

The package `Apia.Templates` contains two templates. `dotnet new apia` creates a project with two use cases, their tests
and an `AGENTS.md`. `dotnet new apia-agents` only creates the `AGENTS.md`. Both take the file from
`templates/apia/AGENTS.md`, and `CLAUDE.md` points to it.

## Why

Apia guides the users of the library to a right model, and warns them about a wrong one before the code is written.
Developers and their agents copy the code they find. So the template shows a like as a fact, and a test in which two
likes overlap.

## Consequences

- All advice for agents is in one file. `docs/writing.md` says what earns an entry.
- A project keeps the copy from the day it was created. Whatever an analyzer can find goes into `Apia.Modelling`.
- `scripts/template-check` packs the library, creates a project from the template and runs its tests. It also builds the project with Snippers.Harsh. CI runs it.

## Rejected

- A file inside the Apia package: agents seldom open the package cache.
- A second list of notes next to the file: the two drift apart.
- The rules of `CLAUDE.md`: they describe the style of this repo, and other people's projects have their own.

## Measured

Three language models wrote nine use cases each from the README without its section on modelling, with and without
`AGENTS.md`. Each model wrote each case in one run.

| | Without | With |
| --- | --- | --- |
| A stock kept as one number | 3 of 3 | 0 of 3 |
| Warnings APIA7001_AccumulatingMember | 7 | 0 |
| Names the compiler could not find | 81 | 19 |

All 19 names were `EntityIndexes`. In each round, one model gave `Match` one type argument, but it takes three. We added
both to the file after these runs.
