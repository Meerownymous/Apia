---
status: accepted
---

# A condition compiles once for each shape

## Decision

Ram, File and the staged saves of a branch test a condition through `ShapeRememberingConditions<T>`. It takes the
values out of a condition and keeps one test for each shape, which it hands the values at each read. A new shape is
interpreted first and compiles beside the read; after 2 048 tests a read waits for the compiling. A search through an
array or a list of values asks a hash set of them.

## Why

.NET 10 compiles a condition 1,4 to 8 times slower than .NET 9: 263 µs for `==`, 742 µs for `Enumerable.Contains`.
Ram, File and a branch compiled each condition at each read, so a read of 500 entities took twice as long as before.
A search of n ids through m entities took n × m steps.

## Consequences

- A read compiles nothing for a shape it has met; a store keeps at most 1 024 shapes.
- A search through ids grows with the entities alone.
- The first read of a new shape takes longer than one compiling at once, once for each shape and store (Measured).
- A condition the key cannot tell apart compiles at each read, as before.
- A new shape starts one task on the thread pool.

## Rejected

- Compiling the shape at the first read: it outlasts the read it serves (Measured).
- Interpreting each condition: it tests each entity 10 to 140 times slower (Measured).
- Waiting for the compiling after 512 tests: a first read took longer (Measured).

## Measured

Release, Ram, a `Contains` read asks one id for each 100 entities; µs for one read, mean of two runs of 1 s:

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

A first read is the median of eight fresh stores. Over a few thousand entities, a first read of a new shape takes 0,15 to
0,3 ms longer than one compiling at once. Compiling a shape with a hash set takes 1 300 µs. Waiting for the compiling
after 512 tests made the first read of 50 000 entities 0,3 ms slower than after 2 048. Interpreting a condition tests
an entity in 185 to 285 ns, compiled in 2 to 19 ns.

File reads of `Contains` on a list took 2 247 µs before and 1 098 µs after at 500 entities, 79 987 µs and
58 110 µs at 50 000.
