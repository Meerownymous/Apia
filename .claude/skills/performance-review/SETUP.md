# Setup

Writes the repo's performance profile, `docs/agents/performance-review.md`: what this skill needs to know
about one repository and cannot find out cheaply on each run. The skill reads it on every run; the
profile lives with the repo, and the skill stays general.

This is a dialogue. Explore, present what you found, settle one section per round with the user, show the
draft, then write.

## 1. Explore

Read whatever exists; assume nothing:

- **Backends.** Every storage engine, driver, adapter or runtime target the code supports: project or
  package names, dependency manifests, the README, the test setup.
- **Infrastructure.** For each backend that needs a database, queue or service: how the project starts it
  (agent docs, build-and-test docs, `CONTRIBUTING.md`, compose files, CI workflows), which environment
  variable or setting points tests at it, and what a test run prints when it is missing.
- **Build and test.** The build and test commands, and constraints the repo documents for agents: restore
  that hangs, ports a sandbox refuses, commands that have to run in the user's terminal.
- **Harness home.** The test project that references the code and every backend; a fixture that runs one
  test over every backend; a factory for a fresh store and what one call costs; the model types and their
  setup, and any type the tests keep incomplete on purpose.
- **Seams.** Architecture docs, decision records and the domain glossary: where the project says a part
  can be replaced.
- **Priced-in costs.** Decision records, the README and design docs that accept a cost on purpose: a
  lock, a repeated read, a per-backend guarantee, a stated bound. Note file and passage.
- **Known traps.** Errors earlier reviews or the docs record as harness mistakes: query constructs a
  translator rejects, setup a backend demands before its first call.
- **Prior output.** Whether `docs/agents/performance-review.md` already exists. If it does, this setup
  updates it.

## 2. Present and ask

Summarise what you found and what is missing. Then take the sections below in order, one question per
round. Lead each with the recommended answer so the user can accept it in a word; quote the passage a
proposal rests on. Skip a section exploration settled beyond doubt, and say that you did.

1. **Backends** — the list, and for each the infrastructure, the start command and the skip signal.
2. **Seams** — the places a fix lands, in the project's own words.
3. **Priced-in costs** — each one quoted with its source and its bound.
4. **Harness home** — test project, fixture, store factory and its cost, usable and unusable model
   types, the run command and where it has to run.
5. **Known traps** — the harness mistakes worth naming in advance.
6. **Defaults** — workload sizes, concurrency levels and the budget per case. Recommend 1, 1 000 and
   50 000 items, concurrency 1, 8 and 64, 20 seconds.

## 3. Confirm

Show the whole draft of `docs/agents/performance-review.md` and the pointer below. Let the user edit
before writing.

## 4. Write

Write the profile with this shape, leaving out a section the user had nothing for:

```markdown
# Performance review

The repo's profile for the `performance-review` skill.

## Backends

| Backend | Infrastructure | Start | Skip signal |
|---|---|---|---|

## Seams

## Priced-in costs

- **[source file, section]** "[quoted passage]" — bound: [what a measurement holds it to]

## Harness home

- Test project:
- Fixture over every backend:
- Fresh store, and what one call costs:
- Model types to use:
- Model types to avoid, and why:
- Run command, and where it runs:

## Known traps

## Defaults

- Workload sizes:
- Concurrency levels:
- Budget per case:
```

Then add a pointer to the agent instructions. Edit `CLAUDE.md` if it exists, else `AGENTS.md`; if neither
exists, ask the user which one to create. Put it under an existing `## Agent skills` heading, or add that
heading; update an existing `### Performance review` block in place:

```markdown
### Performance review

[one line: the backends and where the harness lives]. See `docs/agents/performance-review.md`.
```

## 5. Done

Tell the user the profile is written and that `performance-review` reads it on every run. They can edit it
directly; running this setup again pays off when backends or decision records changed.
