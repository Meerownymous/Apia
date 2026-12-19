---
name: naming-review
description: "Review the names in a codebase along two axes: Truth (does each name, read alone, say what the thing is and does?) and Language (do the names together keep one word per meaning and one form per kind?). A cold reader predicts from the names alone, the code answers, and the review proposes renames. Use when the user wants names checked in a diff or a repo, finds a name confusing, or asks for better names."
---

Two-axis review of the names in a codebase:

- **Truth**: read alone, does each name say what the thing is and does?
- **Language**: read together, do the names keep one word per meaning and one form per kind of thing?

Truth rests on a **cold reading**: a sub-agent that sees the names and nothing else predicts what stands behind them, and the code answers. Whoever has seen the code reads every name as already knowing it, you included.

## Process

### 1. Read the repo's naming guide

Look for rules about names in the agent instructions (`CLAUDE.md`, `AGENTS.md`), the coding standards, the contributing guide and the decision records; for words in the glossary (`CONTEXT.md`, `GLOSSARY.md`), with the ones it says to avoid; and for what a linter already enforces, which stays with the linter.

Where the repo has no such guide, offer the user [SETUP.md](SETUP.md), which derives one from the code and its past renames. If they decline, review on the baseline alone.

On top of the guide, both axes carry the **smell baseline** below. Two rules bind it:

- **The repo overrides.** A documented rule always wins; where it endorses what the baseline would flag, suppress the smell.
- **Always a judgement call.** A smell is a labelled heuristic ("possible Metaphor"), while a breach of the guide can be a hard finding.

Each smell reads *what it is* → *how to fix*.

**Truth**, one name at a time:

- **Place Name**: says where the thing is used or who uses it, and turns false at its second use (`CheckoutValidator` that validates any address). → name what it does by itself.
- **Hidden Kind**: leaves open what kind of thing it is, so a reader cannot tell what it offers (`LatestOrders`: a query, a list, a cache?). → end it with the noun of its kind or interface.
- **Hidden Effect**: something that changes state reads as an answer, or an answer reads as a deed (`user.address()` that saves). → a verb for what acts, a noun for what answers, a stated fact for a boolean.
- **Metaphor**: a word the reader has to translate (`Vault`, `Brain`, `Engine`). → the literal thing.
- **Misplaced Adjective**: the adjective is true of something the thing handles (`TranslatableReader`, where the texts are translatable). → say what the thing does to it.
- **Half Name**: leaves out part of what the thing gives (`StagedItems` that holds stored ones too). → name all of it.
- **Content for Container**: reads as what it holds, yields or tests (`EveryUser`, a filter). → name the thing itself.
- **Mechanism**: tells how it is made, stored or once came to be (`HashMapPrices`, `NewParser`). → what it is.
- **Echo**: says again what the signature says, and leaves open what it leaves open (`Order Order(Order order)`: what becomes of the order?). → the answer (`Discounted(order)`). A signature that leaves nothing open takes the plain word (`Basket Basket()`).
- **Idle Word**: can go without loss (`Data`, `Info`, `Manager`, `Impl`). → drop it, or find the word it stands in for.
- **Flow Doc**: the doc sentence tells the thing's part in a flow: who uses it, what another thing does with it, what comes before or after, why it is needed there ("The state of all orders; every commit that writes one renews it"). → what the thing is, alone; the reason moves to a comment at the step that needs it. Always a hard finding: whoever has to know the flow to understand the sentence is told nothing by it.
- **Frozen Case**: a type or function named for one case of what it could be handed (`AdminAnna` as a class). → take the case as a parameter.

**Language**, the names together:

- **Two Words, One Meaning**: `fetch`, `load` and `get` for the same deed. → one of them.
- **One Word, Two Meanings**: `account` the login and `account` the ledger. → a second word.
- **Broken Family**: siblings of one kind under different forms (`RetryingClient`, `ClientWithCache`, `LoggedClient`). → one form.
- **Sibling-Blind**: as true of its siblings as of itself (`DefaultStore`, `Store` implementing `IStore`). → what the others lack.
- **Borrowed Noun**: ends in the noun of an interface or concept it is none of (`PriceRepository`, a list of prices). → its own noun.
- **Wrong Number**: singular for many, plural for one. → the number of what it is.
- **Misplaced**: the folder says the thing belongs to something it does not, or the name or doc sentence says what it belongs to because the folder does not. → the folder it belongs in; folders, subfolders and where they stand signal belonging.
- **Off Glossary**: a word the glossary says to avoid, or one it has a better word for. → the glossary's word.

### 2. Take the inventory

Pin the scope: with a fixed point from the user (commit, branch, tag), the names that `git diff <fixed-point>...HEAD` adds or changes; otherwise the whole repo. Confirm the fixed point resolves and the diff is non-empty. The names are the types, the members they offer, their private static methods and their constants, or the exported functions, and the parameters of all of these; local names join when the user asks. A private static method is named as an object is, for what it represents, and a constant for the quantity it is. Vendored and generated code stays out.

Write three files to the temp directory, all sorted so that siblings, the names that implement or extend the same thing, stand together:

- **inventory**: kind, name (a member with its owner), what it implements or extends, its doc sentence, path and line.
- **names**: the first three columns.
- **docs**: each declaration line with its constructor parameters, and its doc sentence; private members and constants included.

Done when the inventory's count matches a second count made another way, such as the declaration keywords in the source. An inventory cut by an output limit passes every name it dropped as sound.

Then take the mechanical findings first, from the inventory alone, before any agent reads:

- a thing that carries the bare name of what it implements, or that name in the other number (`Blueprint` implements `IBlueprints`, `Blob` implements `IBlob`);
- a thing that leaves out the noun of what it implements;
- what it implements in the plural where each thing is one, or in the singular where each thing is many;
- a method that is handed what it gives back and carries only the noun of that (`Order Order(Order order)`).

Each is a hard finding. Where the repo can enforce one at build time (a linter, an analyzer) and does not yet, propose that rule along with the rename: a name the build rejects is never reviewed again.

### 3. Spawn the three sub-agents in parallel

**Cold reader prompt** carries the path of the names file and the brief, and leaves the repo unmentioned:

> "Read this one file. For each name, write what you expect behind it: what it is, what it does, what it hands back or changes. Mark each *sure* or *guess*, and say what you could not tell. One line per name, every name in the file, written to a file beside it. These names are all you read."

**Doc reader prompt** carries the path of the docs file and the brief, and leaves the repo unmentioned:

> "Read this one file. Take each sentence as all there is: you know its declaration line and nothing of who uses it. Report every sentence that tells a part in a flow: who uses the thing, what another thing does with it, what happens before or after, why it is needed there, 'still', 'already', 'from now on', 'then', 'so that' pointing at someone else's work. Behaviour of the thing itself passes, and so does the exception its caller meets. For each: the sentence, the word that gives it away, and a sentence that says what the thing is, alone. Every sentence accounted for."

Above 150 names, give each reader a share of them, siblings together.

**Language sub-agent prompt** carries the inventory, the guide's rules and glossary, the Language smells pasted in full, and the brief:

> "List the words these names are built of, and for each what it means in each name that has it. Then report (a) every breach of a documented rule, citing it; (b) every Language smell, with all the names of the family it runs through. Open the source wherever a doc sentence leaves the meaning open. One line per word and per finding."

### 4. Hold the predictions against the code

Spawn a **judge** with the predictions, the inventory, the guide's rules and the Truth smells pasted in full:

> "Hold each prediction against its declaration and doc sentence, and open the source where they leave a doubt. Report every name whose prediction was wrong or a guess: the prediction, the fact, the smell or documented rule behind the gap. A wrong prediction is a finding even where the name looks fine once the code is known. Every name accounted for; under 400 words beside the list."

### 5. Propose

Present `## Truth` and `## Language`, and keep them separate; the doc reader's findings stand under Truth. Then the renames, a table grouped by family: today's name, the proposal, the reason in a few words. Each Flow Doc follows with its new sentence.

Before any of it goes out, hold your own new names and sentences against Flow Doc as well: whoever has just read the code writes the flow into them.

Write each proposal the way a name is found: one sentence that describes the thing by itself, shortened to what its siblings lack. Hold it against both lists of smells, check that it is free, and carry it through the whole family. A name that resists is a **design finding**: the thing does two jobs, does another's job, or should be a parameter. Say which.

Close with the count: names reviewed, names in scope, and what stayed out.

### 6. Rename once the user agrees

Rename whole words across source, files, tests and documents; the recorded history keeps its words. Bring each doc sentence and test name along, then build and run the tests.

What the user turned down or named better is the guide's next line: offer it as a rule, with the before and after.

## Why two axes

- True alone, and foreign among its siblings → **Truth passes, Language fails.** `RecordedCalls` is honest, and everything else says `Logged`.
- At home among its siblings, and false → **Language passes, Truth fails.** The family's form carries a claim this one breaks.

Reporting them separately keeps a tidy family from vouching for a name that misleads.
