# Setup

Writes the repo's naming guide: how a name is found here, and what has turned names down. The skill reads it on every run; the guide lives with the repo, and the skill stays general.

This is a dialogue. Explore, present what you found, settle one section per round with the user, show the draft, then write.

## 1. Explore

- **Past renames** carry the owner's taste better than any rule they could state: `git log --diff-filter=R -M --name-status --format=''` for the files, the commit messages around them for the reasons. Follow each name through its whole chain; the last one is the one that held.
- **Forms.** List every type with what it implements or extends and its doc sentence. Group by parent, and write down the form each family shares, with the members that leave it.
- **Words.** Split the names into words. Note the ones used twice or more and what each means, the meanings that go by several words, and the words that mean several things.
- **Neighbouring rules.** The glossary, the coding standards, the linter's naming rules. The guide points at them and holds only what they leave out.

## 2. Present and ask

Take the sections in order, one question per round. Lead with the recommended answer and the names it rests on, so the user can accept it in a word.

1. **Finding a name**: the steps from a thing to its name. Recommend: describe it by itself in one sentence; read the siblings' names; end with the noun of its kind; put in front what the siblings lack; hold it against the questions.
2. **Shapes**: one form per kind of thing, with examples from the code.
3. **Words**: the words the names are built of, each with its one meaning.
4. **Questions to a name**: each with a name it turned down here and the one that replaced it. A question without such a name waits until it has one.

## 3. Write

Show the whole draft and let the user edit it. Put it beside the repo's other coding rules, or in `docs/agents/naming.md` where there are none, and point at it from `CLAUDE.md` or `AGENTS.md`, whichever exists; ask which to create if neither does.

```markdown
## Names

### Finding a name

### Shapes

| The thing | Its name | Examples |
|---|---|---|

### Words

| Word | Meaning |
|---|---|

### Questions to a name

| Question | Turned down | Became |
|---|---|---|
```

Done when every family in the code has a shape or is named as the exception, and the user has agreed to the draft.
