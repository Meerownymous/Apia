---
status: accepted
---

# A condition reaches a backend as members and values

ADR-0005 decided that Apia owns its condition language, the subset of condition expressions every
backend translates, and left what that subset holds open. This states it, and states where a condition
is held to it.

A condition reaches a backend in two steps, both in `ComposedRecall`, the one place a condition of any
backend passes on its way down. A caller's condition and the condition a scope states therefore meet
the same two steps, and no backend has a rule of its own.

**Every value is evaluated first.** A piece of a condition that names no parameter is a value, and it
reaches the backend as the value it evaluates to, whatever shape it was written in. A piece that names
a parameter stays as it stands, the entity read and the parameter of a lambda written inside the
condition alike: evaluating such a piece here has nothing to bind that parameter to.

**Then the language is read off what is left.** A piece standing as a value is a value, and every other
piece is one the backend has to translate, so the language holds a closed set of them: a member of the
entity read, a comparison of two pieces with `==`, `!=`, `<`, `<=`, `>` or `>=`, such comparisons joined
with `&&` and `||` and negated with `!`, `Contains`, `StartsWith` and `EndsWith` over a string asked
with values, and `Contains` over a collection of values. Every other piece stops the read with a
message naming that construct beside the C# it was written as.

A real Postgres picked both steps and the set. Marten answered `Convert` over a member, a comparison of
two members, and a containment test over an array, a `List` and a `HashSet`. It refused three the
drafts held:

- `Marten does not (yet) support member string.Length`, for `post.Content.Length > 5`, which RAM and
  File answered. A member of a member is structurally the same shape as a member of the entity, and the
  language cannot tell a stored member from a computed one, so it holds the member of the entity read
  and nothing deeper.
- `Marten is not (yet) able to parse 'new [] {…}.Contains(post.AuthorId)' as part of a Contains()
  query`, which RAM and File answered from the array. Marten parses a piece of the condition where it
  can read no value, so "a piece that names no parameter is a value" was true of RAM and File alone
  until every value was evaluated before the read.
- `string.StartsWith(string, StringComparison)`, which the language leaves out: what a backend makes of
  a comparison rule is its own, so the three string reads are held with string arguments alone.

## Considered Options

- **Let each backend refuse what it cannot translate.** Rejected: RAM and File compile the condition
  and translate everything, so they would refuse nothing and the divergence would stand where it is.
- **Hold a chain of members, and let a backend answer for the chain.** Rejected by the measurement
  above: `string.Length` reads like `post.Content` and answers in two backends of three.
- **Hand values down as they were written and let the backend evaluate them.** Rejected by the
  measurement above: Marten parses what it cannot read as a value, so the shape a value was written in
  decides the answer.
- **Read the language off the condition as the author wrote it, before the values are evaluated.**
  Rejected: the two steps then each answer "is the entity read named here" for themselves, and the
  answers differed — a value written with a lambda inside it passed the language and reached Marten
  raw, which is the divergence this ADR closes, one level down. Reading the language off the evaluated
  condition leaves one answer: a value is what stands as one.
- **Push the translatable part of a condition down and sift the rest over what the read returns.**
  Rejected here and kept as its own decision: it answers correctly on every backend and reads the whole
  entity type to do it, which is the cost ADR-0013 took off a point read and ADR-0015 refused for a
  time. Which of the two a memory does belongs to the composition, and that is #79.

## Consequences

Every value of a condition is evaluated once, where a condition compiled in RAM used to evaluate it per
entity, and Marten is handed a constant where it used to walk a closure. `ZonelessCondition` became
`ValuedCondition`: dropping a time's zone is what it does to one kind of value among all of them.

Reading the language off the evaluated condition is what keeps the two steps to one answer, and it costs
the error message the C# an author wrote for the values inside it: a refused
`new[] { "liked" }.Any(…)` is named as `Enumerable.Any in value(System.String[]).Any(…)`. The construct
is named either way, which is what the message is for.

A value written with a lambda inside it, such as `ids.First(id => id != Guid.Empty)`, is refused,
because a piece naming any parameter is left for the backend. An author computes such a value before
the read.

The language refuses `post.Content.Length`, `post.Content.ToUpper()`, arithmetic over a member and a
lambda, which RAM and File could each answer. `ConditionLanguageTests` asks one family per test on every
backend and pins each refusal to its message, and every refusal row failed against the code as it stood.

A rule a scope states as a condition is held to the language, so a scope whose rule the language cannot
state answers `None` to `IScope.Condition` and leaves `Includes` to apply it.
