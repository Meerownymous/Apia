---
status: accepted
---

# A condition compiles once for each shape

## Decision

Ram, File and the staged saves of a branch test a condition through `ShapeRememberingConditions<T>`. It keeps one test
for each shape of a condition. Each read passes its values to that test. A new shape is interpreted at first, while it
compiles in the background. After 2 048 tests, a read waits until it is compiled. A search in an array or a list of
values uses a hash set.

## Why

.NET 10 compiles a condition 1,4 to 8 times slower than .NET 9: 263 µs for `==`, 742 µs for `Enumerable.Contains`. Ram,
File and branches compiled each condition at each read, so a read of 500 entities took twice as long as on .NET 9. A
search for n ids in m entities took n × m steps.

## Consequences

- A read of a known shape compiles nothing. A store keeps at most 1 024 shapes.
- A search for ids only grows with the number of entities.
- The first read of a new shape takes longer than if we compiled at once, once per shape and store.
- If a shape cannot be told apart from another one, its condition compiles at each read.
- A new shape starts one task on the thread pool.

## Rejected

- Compiling the shape at the first read: it takes longer than the read itself (Measured).
- Interpreting each condition: it tests each entity 10 to 140 times slower (Measured).
- Waiting for the compiling after 512 tests: a first read took longer (Measured).

## Measured

Release, Ram. A `Contains` read asks for one id per 100 entities. µs for one read, mean of two runs of 1 s:

| Read | Entities | .NET 9 | .NET 10 before | .NET 10 |
| --- | --- | --- | --- | --- |
| `Contains` on an array | 500 | 440 | 990 | 103 |
| `Contains` on an array | 50 000 | 19 170 | 19 283 | 1 239 |
| `Contains` on a list | 50 000 | 19 204 | 16 790 | 1 271 |
| `==` | 500 | 276 | 423 | 51 |
| `==` | 50 000 | 989 | 1 050 | 905 |
| `Contains` with 10 staged saves | 500 | 765 | 1 800 | 132 |
| `Contains` with 10 staged saves | 50 000 | 22 824 | 22 270 | 2 741 |
| First read of `Contains`, fresh store | 500 | 790 | 1 427 | 584 |
| First read through a fresh branch | 500 | 875 | 2 250 | 352 |

A first read is the median of eight fresh stores. With a few thousand entities, a first read of a new shape takes 0,15
to 0,3 ms longer than if we compiled at once. Compiling a shape with a hash set takes 1 300 µs. When we waited for the
compiling after 512 tests, the first read of 50 000 entities was 0,3 ms slower than with 2 048. An interpreted condition
tests an entity in 185 to 285 ns, a compiled one in 2 to 19 ns.

File reads of `Contains` on a list took 2 247 µs before and 1 098 µs after at 500 entities. At 50 000 they took
79 987 µs before and 58 110 µs after.
