# Detecting conflicts on query reads: answer comparison and its alternatives

Research notes, December 2026. A decision made on a query result can go wrong through write skew or
phantoms. Can a commit protect it by asking every query again and comparing the answers? And what else
could do this job? The notes check that idea against the literature and production systems, and weigh it
against the alternatives for Apia's three backends.

Each claim is cited inline. Claims I could not check against the primary source are marked
**[unverified]**, and I say what they rest on instead. "Apia today" statements come from the source in
this worktree (`src/Apia/StoreBranch.cs`, `StagedEntities.cs`, `StagedTypeChanges.cs`,
`src/Apia.Postgres/PostgresBranch.cs`, `PostgresStore.cs`, `src/Apia.Ram/RamStore.cs`,
`src/Apia.File/FileStore.cs`).

---

## Verdict in brief

- **Answer comparison is established. It is value-based validation applied at query granularity.**
  Hekaton, the SQL Server In-Memory OLTP engine, detects phantoms this way. It runs the reads again at
  commit and checks that they would still return the same. Its serializable transactions keep a *scan
  set* and repeat every index scan at commit
  ([Diaconu et al., SIGMOD 2013, §6.2.1](https://www.microsoft.com/en-us/research/wp-content/uploads/2013/06/Hekaton-Sigmod2013-final.pdf);
  [Larson et al., PVLDB 5(4) 2011, §1, §3.2](https://vldb.org/pvldb/vol5/p298_per-akelarson_vldb2012.pdf)).
  The techniques above compare versions. Comparing *values* is called "value-based validation" (VBV) in
  software transactional memory. NOrec is the reference design
  ([Dalessandro, Spear, Scott, PPoPP 2010, §2.1](https://www.cs.rochester.edu/u/scott/papers/2010_ppopp_NOrec.pdf)).
  It is a small generalisation to compare a query's *computed result* (a count, a projection) in place
  of the rows it scanned. I found no production database that does exactly that. Calvin's OLLP is the
  closest: it re-checks the results of a "reconnaissance query" before running the real transaction
  ([Thomson et al., SIGMOD 2012, §3.2.1](http://cs.yale.edu/homes/thomson/publications/calvin-sigmod12.pdf)).
- **The approach is sound, including under ABA, on three conditions.** All remembered reads must be
  re-checked at one instant. That check and the write must form one atomic step. The re-run must ask the
  *same* question, which means the same captured values and the same view of the branch's own staged
  writes. The last condition is a pitfall specific to Apia (§3.4).
- **Top three alternatives for Apia:**
  1. **Delegate to PostgreSQL SERIALIZABLE (SSI)** on the Postgres backend
     ([Ports & Grittner, PVLDB 5(12) 2012](https://vldb.org/pvldb/vol5/p1850_danrkports_vldb2012.pdf)).
  2. **Predicate validation**, as in precision locking: remember each read's condition and test the
     entities other branches wrote against it
     ([Neumann, Mühlbauer, Kemper, SIGMOD 2015, §2.3](https://db.in.tum.de/~muehlbau/papers/mvcc.pdf)).
  3. **Materialising the conflict**: an application pattern that Apia's existing id-version check
     already enforces once commit is atomic
     ([Fekete et al., TODS 30(2) 2005, §5.1](https://www.cse.iitb.ac.in/infolab/Data/Courses/CS632/2009/Papers/p492-fekete.pdf)).
- **Recommendation:** first make the commit's check and write one atomic step in every backend. That is
  a prerequisite for anything here and also closes today's TOCTOU (time-of-check to time-of-use) gap.
  Then keep answer comparison as the contract, with the guards in §3. Add a fast path with a commit
  counter per type, so that unchanged types are not queried again. On Postgres, run the commit section (re-ask, compare,
  write) as one short transaction, either serialised by an advisory lock or at SERIALIZABLE. Do not hold
  a SERIALIZABLE transaction open for the whole branch. See §4.

---

## 0. The problem in the literature's terms

- The two failures in the brief are standard anomalies. "Two branches each count 99 bookings and both
  insert" is **write skew** (A5B: `r1[x]...r2[y]...w1[y]...w2[x]...(c1 and c2 occur)`). The username
  check is the **phantom** (P3: T1 reads the set satisfying a search condition, and T2 creates an item
  that satisfies it)
  ([Berenson et al., "A Critique of ANSI SQL Isolation Levels", SIGMOD 1995, §2 and §4](https://arxiv.org/pdf/cs/0701157)).
- Eswaran et al. had already named the phantom in 1976. Locking only the tuples that exist is not
  enough. To keep a "does not exist" answer true, a transaction has to lock "nonexistent tuples", which
  they call *phantoms*
  ([Eswaran, Gray, Lorie, Traiger, CACM 19(11):624–633, 1976, section "Predicate Locks"](https://www.csd.uoc.gr/~hy460/pdf/p624-eswaran.pdf)).
- MySQL's manual defines a phantom almost word for word as answer comparison: the phantom problem
  "occurs within a transaction when the same query produces different sets of rows at different times"
  ([MySQL 8.4 Reference Manual, §17.7.4 Phantom Rows](https://dev.mysql.com/doc/refman/8.4/en/innodb-next-key-locking.html)).
- Larson et al. split serializability for an optimistic multiversion engine into two obligations.
  **Read stability:** a version read is still the visible version at commit. **Phantom avoidance:** the
  transaction's scans "would not return additional new versions". Each can be met by locking or by
  validating before commit. For phantoms, validation means "rescanning to check for new versions before
  commit" ([Larson et al., PVLDB 5(4) 2011, §1](https://vldb.org/pvldb/vol5/p298_per-akelarson_vldb2012.pdf)).
  Apia today meets read stability for `Entity(id)` reads, including reads that found nothing. It meets
  neither obligation for `All()`, `Matching()` or queries (`StagedEntities.cs`).
- **Apia's TOCTOU gap is real in all three backends:**
  - `StoreBranch.Commit` calls `StaleReads` and then writes, with no lock between the two steps.
  - The Ram store is a `ConcurrentDictionary` with no commit-wide lock.
  - The File store locks per type file, and only around a single read or a single write.
  - The Postgres branch uses `LightweightSession`, Marten's default `ReadCommitted` session, which opens
    a connection per operation. It then calls `SaveChangesAsync` with plain `Store` calls and no
    expected version.

  Marten documents both the default isolation level and the per-operation connection
  ([Marten docs: Sessions](https://martendb.io/documents/sessions.html)). Marten only checks versions at
  save if you turn on optimistic concurrency for the document type. Then the check is part of the save: "nothing in the batch is committed" if one document fails it
  ([Marten docs: Optimistic Concurrency](https://martendb.io/documents/concurrency.html)).
  `PostgresMemory` states that "Apia does not configure Marten".

---

## 1. Is answer comparison an established technique?

### 1.1 Optimistic concurrency control and validation (Kung & Robinson 1981)

- Kung & Robinson split a transaction into a read phase, a validation phase and a write phase. The
  validation condition is based on transaction numbers. One of its cases: "the write set of Ti does not
  intersect the read set of Tj, and Ti completes its write phase before Tj starts its write phase"
  ([Kung & Robinson, "On Optimistic Methods for Concurrency Control", ACM TODS 6(2):213–226, 1981, §3.1](https://www.eecs.harvard.edu/~htk/publication/1981-tods-kung-robinson.pdf)).
- Their *serial validation* puts "the assignment of a transaction number, validation, and the
  subsequent write phase all in a critical section" (§4). This is the original answer to the atomicity
  question in §3.7 below.
- Validation compares the read set with the **write sets** of transactions that committed in the
  meantime. It does not re-read anything. The read set is a set of object names, so on its own it cannot
  see phantoms. Kung & Robinson apply it to B-trees, where they choose tree nodes as the read set (§6).
- Write sets can only be kept for a bounded time. Kung & Robinson's rule: "if old write sets are
  unavailable, validation fails, and the transaction is backed up" (§3.3). The same rule applies to
  predicate validation in Apia (§4.2).
- The terms **backward-oriented** and **forward-oriented** validation (BOCC/FOCC) come from Härder,
  "Observations on optimistic concurrency control schemes", *Information Systems* 9(2):111–120, 1984
  ([doi:10.1016/0306-4379(84)90020-6](https://doi.org/10.1016/0306-4379(84)90020-6)). Backward
  validation checks the committing transaction's reads against the writes of transactions that already
  committed. Forward validation checks its writes against the reads of transactions still running.
  **[unverified]**: I did not obtain Härder's text. The attribution and definitions rest on secondary
  summaries. Kung & Robinson do not use these terms. In these terms, answer comparison is a
  *backward* scheme: it looks at the effect of already-committed writes on the committing branch's
  reads.

### 1.2 Read-set validation by version (Silo, Hekaton): what Apia already does for `Entity(id)`

- **Silo:**
  - Keeps a read set of records together with the TID each record had when read.
  - At commit, Phase 1 locks every record in the write set. Phase 2 aborts if any read record "has a
    different TID than that observed during execution, is no longer the latest version for its key, or
    is locked by a different transaction". Phase 3 writes.
  - Serializability is argued by reduction to strict two-phase locking
    ([Tu et al., "Speedy Transactions in Multicore In-Memory Databases", SOSP 2013, §4.4](https://people.csail.mit.edu/stephentu/papers/silo.pdf)).
  - This is Apia's `StagedTypeChanges.StaleReads` with the locking that Apia lacks.
- **Silo phantoms (node-set validation):**
  - A range scan adds the B+-tree leaf nodes that overlap the range, with their version numbers, to a
    *node-set*.
  - Phase 2 checks that those versions haven't changed, "which ensures that no new keys have been added or
    removed within the ranges examined".
  - A failed lookup adds "the node that would contain the missing key" (§4.6). When Apia remembers an id
    as "absent", it does the same for a single id.
  - Node-set validation compares *structure versions*. It is sound but coarser than the
    predicate: any insert into the same leaf counts as a conflict.
- **Hekaton** (SQL Server In-Memory OLTP):
  - Read validation "checks that the versions it read are visible as of the transaction's end time".
  - "To check for phantoms, it repeats all its index scans looking for versions that have become visible
    since the transaction began."
  - Each transaction maintains "a read set … and a scan set containing information needed to repeat
    scans" ([Diaconu et al., "Hekaton: SQL Server's Memory-Optimized OLTP Engine", SIGMOD 2013, §6.2.1](https://www.microsoft.com/en-us/research/wp-content/uploads/2013/06/Hekaton-Sigmod2013-final.pdf);
    the same design with the `ReadSet`/`ScanSet` fields is in
    [Larson et al. 2011, §3.1–3.2](https://vldb.org/pvldb/vol5/p298_per-akelarson_vldb2012.pdf)).
  - It ships in SQL Server. Error 41325 is "Serializable validation failure. A new row was inserted into
    a range that was scanned earlier by the present transaction. We call this a phantom row." The
    product docs describe validation as checking "whether the transaction inserted a row into any data
    range it scanned"
    ([Microsoft Learn: Transactions with Memory-Optimized Tables](https://learn.microsoft.com/en-us/sql/relational-databases/in-memory-oltp/transactions-with-memory-optimized-tables)).
  - The authors report this cost: the optimistic multiversion scheme loses 10–19% throughput for
    serializability, because it "has to repeat each scan during validation". A transaction that asks for
    the higher isolation level "bears the full cost" ([Larson et al. 2011, §5.1](https://vldb.org/pvldb/vol5/p298_per-akelarson_vldb2012.pdf)).
- **How Hekaton differs from answer comparison:** the repeated scan looks for *new visible versions in
  the scanned range*. It does not compare a computed result. A count that is still 99 after one booking
  was inserted and another deleted would fail Hekaton validation, but would pass answer comparison
  (§3.3).

### 1.3 Value-based validation (NOrec and predecessors): comparing values where others compare versions

- NOrec logs "the address of the location and the value read". "Validation consists of re-reading the
  addresses and verifying that there exists a time (namely now) at which all of the transaction's reads
  could have occurred atomically"
  ([Dalessandro, Spear, Scott, "NOrec: Streamlining STM by Abolishing Ownership Records", PPoPP 2010, §2.1](https://www.cs.rochester.edu/u/scott/papers/2010_ppopp_NOrec.pdf)).
- The paper credits earlier VBV to Harris & Fraser (revocable locks), Ding et al. (speculative
  parallelisation) and JudoSTM (§2.1). It says VBV "introduces no false conflicts above the level of a
  word".
- Atomicity in NOrec comes from a global sequence lock. It "provides for only a single active committing
  writer at a time". Validation happens *before* the lock is taken, and is repeated if
  another writer committed in between (§2.1, commit protocol).
- Of all named techniques, this one is closest to the proposal. Answer comparison is VBV where the "location" is
  a query and the "value" is its answer.

### 1.4 Other systems that re-check read *results*

- **Calvin** (deterministic database): transactions whose read/write sets depend on reads ("dependent
  transactions") first run a "reconnaissance query". After the real transaction is sequenced, "the read
  results must be rechecked", and the transaction is restarted if the reconnoitered set "is no longer
  valid" ([Thomson et al., "Calvin: Fast Distributed Transactions for Partitioned Database Systems", SIGMOD 2012, §3.2.1](http://cs.yale.edu/homes/thomson/publications/calvin-sigmod12.pdf)).
  Atomicity comes from deterministic, sequenced execution.
- **FoundationDB:** a transaction "is conflict free if and only if there have been no writes to any key
  that was read by that transaction between the time the transaction started and the commit time". Range
  reads are tracked as key *ranges*
  ([FoundationDB Developer Guide, "Conflict ranges" and "How FoundationDB Detects Conflicts"](https://apple.github.io/foundationdb/developer-guide.html)).
  FoundationDB validates read ranges against later writes. It does not re-run reads.

### 1.5 Verdict on Q1

| Technique (source) | What is remembered | What is checked at commit | Production? |
|---|---|---|---|
| OCC validation (Kung & Robinson 1981) | read set (object ids) | intersection with write sets committed since start | the basis of every later OCC scheme |
| Read-set version validation (Silo; Hekaton) | records + version/TID | version unchanged | Hekaton ships in SQL Server |
| Scan-set re-execution (Hekaton) | how to repeat each scan | repeated scan finds no newly visible version | SQL Server In-Memory OLTP (error 41325) |
| Node-set validation (Silo) | B+-tree leaves + versions | leaf versions unchanged | research system |
| Value-based validation (NOrec, JudoSTM) | location + value | re-read value equal | STM research / libraries |
| Reconnaissance re-check (Calvin OLLP) | reconnaissance read results | results still valid | research system |
| Read conflict ranges (FoundationDB) | key ranges read | no write in range since read version | FoundationDB |
| **Answer comparison (proposal)** | query + computed answer | re-asked answer equal | **no production system found** that compares computed query results |

Re-executing reads at commit is established. Hekaton is the production precedent, and it re-executes
scans. Value comparison is established too (NOrec). Comparing *aggregated answers* is a sound extension
of both (§3.3). I found no named production system that does it, which is where this is novel.

---

## 2. Alternatives: mechanism, cost, precision

### 2.1 Predicate locks (Eswaran et al. 1976)

- **Mechanism:** a transaction locks "any subset of a relation by specifying such a predicate", so
  phantoms (tuples that do not exist yet) are covered
  ([Eswaran et al. 1976, "Predicate Locks"](https://www.csd.uoc.gr/~hy460/pdf/p624-eswaran.pdf)).
- **Cost and precision:**
  - Deciding whether two arbitrary predicates overlap is "recursively unsolvable". The paper limits
    itself to "simple predicates" (Boolean combinations of atomic comparisons). For those, the conflict
    test reduces to satisfiability.
  - Precision is predicate-exact.
  - Locks block, so this is pessimistic, and the satisfiability test is expensive.
  - No mainstream engine implements true predicate locks. They use index-range locks instead (§2.3;
    [Ports & Grittner 2012, §5.2.1](https://vldb.org/pvldb/vol5/p1850_danrkports_vldb2012.pdf)).

### 2.2 Precision locks (Jordan, Banerjee, Batman 1981) and predicate validation (HyPer, 2015)

- **Mechanism:** reads register predicates. Writes test the *concrete tuple* they write against the
  registered predicates. This avoids the predicate-versus-predicate problem.
- Citation: J. R. Jordan, J. Banerjee, R. B. Batman, "Precision Locks", SIGMOD 1981, pp. 143–147.
  **[unverified]**: I could not obtain the paper. The description rests on Neumann et al. (below) and on
  the paper's abstract as indexed by
  [scilit](https://scilit.com/publications/29750331f0b10ae3ba59ef11b80a5932).
- **Optimistic form (HyPer):**
  - Neumann, Mühlbauer & Kemper adapt precision locking into commit-time validation. It "verifies that
    the (extensional) writes of recently committed transactions do not intersect with the (intensional)
    read predicate space of a committing transaction"
    ([Neumann, Mühlbauer, Kemper, "Fast Serializable Multi-Version Concurrency Control for Main-Memory Database Systems", SIGMOD 2015, abstract and §2.3](https://db.in.tum.de/~muehlbau/papers/mvcc.pdf)).
  - For each version created by a transaction that committed after T started, check whether it
    "satisfies any of T's selection predicates". For a deletion, check membership in T's read set. For
    an update, check "both, the before image as well as the after image".
  - "This object-by-predicate based validation eliminates the undecidability problem inherent in other
    approaches that require predicate-by-predicate validation" (§2.3).
- **Cost:** validation work is bounded by "the number of recently changed and committed data objects,
  no matter how large the read set of the transaction was" (§2.3). This is the key cost advantage over
  re-execution. HyPer commits in "a short exclusive critical section by first drawing the
  commitTime-stamp, validating the transaction, and inserting commit records into the redo log" (§2.7).
- **Precision:** record-level, refined to attribute-level ("SR-AL") to cut false positives (§2.3).
  Index-nested-loop joins log the values read and "coarsen these values to ranges", which trades
  precision for space (§2.3).
- **Fit for Apia:**
  - `Matching(Expression<Func<T,bool>>)` already *is* an intensional predicate, and `All()` is the
    predicate `true`.
  - Testing a written entity against a C# predicate is just evaluating it, so it is decidable. Eswaran's
    undecidability does not apply.
  - Two things are missing. We would need a log of recently committed writes with before and after
    images. We would also need a way to cover overrides, whose predicates are opaque (§4.2).

### 2.3 Range and next-key locks (ARIES/KVL; InnoDB)

- **Mechanism:**
  - Lock index keys plus the gap before them. An insert must check the lock on the *next* key, so a
    reader holding that key blocks inserts into the range it scanned.
  - Mohan calls this "range locking via next key locking", used "instead of using predicate locking …
    to get a similar effect". It is "a conservative approach", because the next-key lock may be held
    "for a totally different reason"
    ([Mohan, "ARIES/KVL", VLDB 1990, Brisbane](https://www.vldb.org/conf/1990/P392.PDF)).
  - InnoDB "uses next-key locks for searches and index scans, which prevents phantom rows" at its
    default REPEATABLE READ level
    ([MySQL 8.4 Manual, §17.7.1 InnoDB Locking](https://dev.mysql.com/doc/refman/8.4/en/innodb-locking.html)).
  - The manual recommends it for uniqueness: read "in share mode", and the next-key lock "enables you to
    'lock' the nonexistence of something in your table"
    ([MySQL 8.4, §17.7.4](https://dev.mysql.com/doc/refman/8.4/en/innodb-next-key-locking.html)).
- **Cost and precision:**
  - Pessimistic, so blocking and deadlocks are possible.
  - Precision depends on the index, because a range scan locks key ranges of that index.
  - It needs an ordered index on the predicate's attribute.
  - PostgreSQL doesn't have it. It uses SIREAD index-range locks for SSI instead (§2.4).
- **Fit for Apia:** none of the three backends has an ordered index Apia controls. It also conflicts
  with Apia's optimistic `Commit() -> Stale` contract.

### 2.4 Serializable Snapshot Isolation (Cahill, Röhm, Fekete 2008; PostgreSQL)

- **Origin:** M. J. Cahill, U. Röhm, A. D. Fekete, "Serializable Isolation for Snapshot Databases",
  SIGMOD 2008, pp. 729–738, doi:10.1145/1376616.1376690. **[unverified]**: I could not retrieve the
  paper's text. The mechanism below is cited from Ports & Grittner, who describe and implement it.
- **Mechanism:**
  - Snapshot isolation plus runtime detection of "dangerous structures": a transaction with both an
    incoming and an outgoing rw-antidependency. Every non-serialisable SI history contains one.
  - Reads take SIREAD "locks" that "do not block conflicting writes". "a conflict between a SIREAD lock
    and a write lock flags an rw-antidependency"
    ([Ports & Grittner, "Serializable Snapshot Isolation in PostgreSQL", PVLDB 5(12) 2012, §3](https://vldb.org/pvldb/vol5/p1850_danrkports_vldb2012.pdf)).
  - It "may have false positives because not every dangerous structure is part of a cycle" (§3).
- **Predicate reads in PostgreSQL:**
  - Handled with index-range locks. B+-tree locks are "acquired at page granularity". Heap and index
    locks can be "promoted to coarser granularities" (§5.2.1).
  - PostgreSQL 11 added "predicate locking for hash, GiST and GIN indexes"
    ([PostgreSQL 11 release notes, E.23.3.1.3](https://www.postgresql.org/docs/release/11.0/)).
  - "A sequential scan will always necessitate a relation-level predicate lock"
    ([PostgreSQL docs, §13.2.3 Serializable Isolation Level](https://www.postgresql.org/docs/current/transaction-iso.html)).
- **Contract with the application (same docs page):**
  - Applications "must be prepared to retry transactions due to serialization failures", which "always
    return with an SQLSTATE value of '40001'".
  - Data read "not be considered valid until the transaction which read it has successfully committed".
  - The guarantee is stated for "any set of successfully committed concurrent Serializable
    transactions".
  - Ports & Grittner check "whether that the writer was a serializable transaction, as opposed to one
    running with a weaker isolation level" (§7). Writers at READ COMMITTED are not covered.
- **Cost:** Ports & Grittner report performance "similar to snapshot isolation", well ahead of strict
  2PL on read-heavy workloads (§9). The docs advise keeping transactions short ("Don't leave connections
  dangling 'idle in transaction'") and declaring `READ ONLY` where possible (§13.2.3).
- **When aborts surface:** dangerous structures are resolved when detected, with an extra check at
  commit (§5.4). A serialization failure can therefore surface on an ordinary statement as well as at
  `COMMIT`. **[unverified in the docs text]**: the docs page itself does not say on which statements
  40001 can appear. This rests on the §5.4 rules.

### 2.5 FoundationDB read conflict ranges

- **Mechanism:** "FoundationDB tracks the ranges of keys each transaction reads and writes". Two
  concurrent transactions conflict "if the first to commit writes a value that the second reads".
- A conflict is reported only by `commit` (`not_committed`). Reads never fail.
- Resolvers keep in memory the written keys of each commit version. Snapshot reads opt out. Applications
  can add read conflict ranges by hand ("behaves as if the client is reading the range").
- Atomic operations "do not add read conflict ranges"
  ([FoundationDB Developer Guide](https://apple.github.io/foundationdb/developer-guide.html)).
- **Cost and precision:** range-exact over an ordered key space. It needs keys whose order matches the
  predicate. It is backward validation against written keys, with no re-execution.

### 2.6 Datomic: a serialised transactor, transaction functions and `:db/cas`

- **Mechanism:**
  - Writes are "fully serialized"
    ([Datomic docs: ACID](https://docs.datomic.com/transactions/acid.html)).
  - A transaction function is "a pure function `[db-before, args] -> tx-data`" that runs on the
    transactor, "inside the serialized pipeline of transactions for a database".
  - `:db/cas` aborts the transaction if the current value differs from the expected one
    ([Datomic docs: Transaction Functions](https://docs.datomic.com/transactions/transaction-functions.html)).
- **Precision and cost:** exact, because the check runs on the in-transaction database value. Throughput
  is bounded by the single serialised pipeline.
- **Fit for Apia:** the decision ("count < 100, so insert") moves out of the use case and into a function
  that runs at commit. That changes the use-case API.

### 2.7 Escrow and commutative operations (O'Neil 1986)

- **Mechanism:** aggregate fields (inventory, balances) get "Escrow-type" updates. Before accepting an
  increment or decrement with a bound test, the system guarantees "that the update can be performed at
  any time in the future, and in any order with any subset of updates for which this guarantee has
  already been made". Such updates "can be committed in any order"
  ([O'Neil, "The Escrow Transactional Method", ACM TODS 11(4):405–430, 1986, §1.4](https://www.cs.umb.edu/~poneil/EscrowTM.pdf)).
  FoundationDB's atomic `add` is the same commutative idea without the bound
  ([FoundationDB Developer Guide, "Atomic operations"](https://apple.github.io/foundationdb/developer-guide.html)).
- **Precision and cost:** no conflicts on hot counters as long as the bound holds. It only works for
  quantities with commutative updates and bound tests, and needs a typed "expert" store.
- **Fit for Apia:** it fits a special case such as "seats remaining". It is not a general answer for
  queries.

### 2.8 Materialising the conflict, and promotion (Fekete et al. 2005)

- **Mechanism:** "invent a new data item that materializes the conflict, and add to each program
  involved a statement that updates this item". This "works particularly well for predicate conflicts".
- Split the item by its parameters, for example into `TotalHours(eid, day, total)` rows in place of one
  global row. Inserting that row when absent lets "the system-enforced primary key constraint …
  guarantee that there are no cases of write skew".
- *Promotion* turns a read into an identity write, or `SELECT FOR UPDATE` in Oracle
  ([Fekete, Liarokapis, O'Neil, O'Neil, Shasha, "Making Snapshot Isolation Serializable", ACM TODS 30(2):492–528, 2005, §5.1–5.2, pp. 525–526](https://www.cse.iitb.ac.in/infolab/Data/Courses/CS632/2009/Papers/p492-fekete.pdf)).
- **Fit for Apia:** this already works with Apia's id-version check, once commit is atomic:
  - **Concert:** each booking use case reads a `ConcertCapacity` entity by id (version remembered) and
    saves it with the count incremented. The second one to commit goes Stale.
  - **Username:** derive the id deterministically from the username, for example a name-based GUID, and
    read it with `Entity(id)`. The id comes back absent and is remembered. The second one to insert goes
    Stale through the existing "arrived" check.
- **Cost and precision:** exact and cheap: one entity read and one write. The cost moves to the domain
  model, because every writer of the invariant has to touch the materialised entity.

### 2.9 DynamoDB conditional writes and `TransactWriteItems` `ConditionCheck`

- **Mechanism:**
  - `TransactWriteItems` groups up to 100 actions atomically.
  - `ConditionCheck` "applies a condition to an item that is not being modified by the transaction". The
    whole request is rejected if "a condition in one of the condition expressions is not met"
    ([DynamoDB API: TransactWriteItems](https://docs.aws.amazon.com/amazondynamodb/latest/APIReference/API_TransactWriteItems.html)).
  - Conditions name items by primary key. "Transactions cannot be performed using indexes".
  - `Query` and `Scan` are only *read-committed* relative to transactions
    ([DynamoDB Developer Guide: Transactions — how it works](https://docs.aws.amazon.com/amazondynamodb/latest/developerguide/transaction-apis.html)).
- **Precision:** per-item only. Predicates over sets have to be materialised into items first (§2.8).
  This is exactly the level Apia's `Entity(id)` check already covers.

### 2.10 Deterministic databases (Calvin)

- **Mechanism:** sequence transactions into a global order first, then execute them deterministically
  with locks acquired in that order. This needs "advance knowledge of all transactions' read/write
  sets". Dependent transactions use OLLP reconnaissance queries plus re-checking
  ([Thomson et al. 2012, §2, §3.2.1](http://cs.yale.edu/homes/thomson/publications/calvin-sigmod12.pdf)).
- **Fit for Apia:** the use case would have to be resubmittable as a deterministic transaction. That
  changes the API and the execution model. Its OLLP re-check is itself a form of answer comparison.

### 2.11 Aggregate consistency boundaries (DDD)

- **Concept:** "aggregate is synonymous with transactional consistency boundary". "A properly designed
  aggregate is one that can be modified in any way required by the business with its invariants
  completely consistent within a single transaction". And "a properly designed bounded context modifies
  only one aggregate instance per transaction in all cases"
  ([Vernon, "Effective Aggregate Design, Part I", 2011](https://www.dddcommunity.org/wp-content/uploads/files/pdf_articles/Vernon_2011_1.pdf)).
  The concept comes from E. Evans, *Domain-Driven Design*, Addison-Wesley 2003, ch. 6 "Aggregates".
  **[unverified]**: I did not re-read Evans for these notes.
- **Fit for Apia:** this is materialising the conflict (§2.8) as a modelling rule. "Concert" becomes the
  aggregate that owns its bookings or its seat count. Apia's id-version check then protects the
  invariant without any query tracking.

### 2.12 CRDTs and coordination avoidance

- **CRDTs:** replicas "accept updates without remote synchronisation" and are "guaranteed to converge"
  ([Shapiro, Preguiça, Baquero, Zawirski, "Conflict-free Replicated Data Types", SSS 2011, LNCS 6976, abstract](https://www.cs.tufts.edu/~nr/cs257/archive/marc-shapiro/CRDTs_SSS-2011.pdf)).
  The paper lists "the classes of invariants that can be supported by a CRDT" as future work (§
  "Conclusion").
- **Which invariants need coordination:** Bailis et al. answer this. Uniqueness "is not I-confluent for
  inserts of unique values" (Claim 3). A row-level less-than threshold is not I-confluent under increment
  (Claims 11–14). Not I-confluent means these invariants *require* coordination
  ([Bailis et al., "Coordination Avoidance in Database Systems", PVLDB 8(3) 2014, §5; extended version arXiv:1402.2237](https://arxiv.org/pdf/1402.2237)).
- **Fit for Apia:** our two examples are the seat cap and a unique name that the user chooses. These are
  exactly the invariants that cannot do without coordination. CRDTs are not an alternative for them. Bailis et al. do
  note that system-assigned unique ids *can* be coordination-free (Claim 4), which is why Apia's fresh
  GUIDs cause no trouble.

---

## 3. Pitfalls of answer comparison specifically

### 3.1 Cost of re-running scans

- Every remembered query runs twice. If the re-run sits inside the atomic commit section (§3.7), that
  section grows with the cost of the queries, and **all commits queue behind it**.
- Kung & Robinson keep the critical section short and do the expensive parts outside it where they can
  ([1981, §4–5](https://www.eecs.harvard.edu/~htk/publication/1981-tods-kung-robinson.pdf)). NOrec
  validates *before* taking the commit lock and revalidates only if another writer got in
  ([2010, §2.1](https://www.cs.rochester.edu/u/scott/papers/2010_ppopp_NOrec.pdf)). Hekaton measured
  the repeated scans as the main serializability overhead
  ([Larson et al. 2011, §5.1](https://vldb.org/pvldb/vol5/p298_per-akelarson_vldb2012.pdf)).
- **Apia-specific:** `FileStore.Read` deserialises the whole type file on every `Entity`, `All` or
  `Matching` call. So running a File query again costs a full file read for each type it touches.
- **Mitigation, modelled on NOrec's sequence number and Kung & Robinson's `tnc`:**
  - Keep a commit counter per entity type, incremented inside the commit section.
  - Record the counters of the types a query touched when it was asked.
  - At commit, don't run the query again if none of those counters moved, because the answer cannot
    have changed.
  - Which types a default-implementation query touches can be observed by running it against a
    recording `IMemory` decorator. An override may read past the memory, so it must either declare its
    types or always be re-run.
  - This is my own design proposal, without a citation.

### 3.2 False positives: the answer changed but the decision would not have

- Answer comparison only fires when the answer changed. Only comparing *decisions* would be more precise.
  The other optimistic options are less precise:
  - Version or node checks (Silo) also fire on unrelated changes in the same leaf or record.
  - Predicate validation fires on *any* matching write (HyPer §2.3).
  - SSI fires on dangerous structures that are not cycles, and on page-level or relation-level lock
    promotion (Ports & Grittner §3, §5.2.1).
- It still fires when the answer has more detail than the decision needed. A query returning the full list of
  bookings goes Stale on any new booking, even at 10 of 100 seats.
- Mitigation: tell query authors to return what the decision needs, for example
  `HasFreeSeat: bool` or a count in place of the list.

### 3.3 ABA: the answer returns to the same value. Is it safe?

- **Yes, under the conditions below.** NOrec's argument, "there exists a time (namely now) at which all
  of the transaction's reads could have occurred atomically"
  ([2010, §2.1](https://www.cs.rochester.edu/u/scott/papers/2010_ppopp_NOrec.pdf)), carries over.
  Suppose every remembered answer is re-obtained at one instant *t*, inside the same atomic step that
  then writes. A branch whose writes depend only on those answers would have produced the same writes
  had it run entirely at *t*. The commit history is then equivalent to a serial one in which the branch
  runs at *t*. An answer going 99 → 100 → 99 in between is harmless, because the branch's decision is a
  function of the answer.
- This is my argument. It applies NOrec's to answers of queries, and I have no citation for that step.
  Its conditions:
  1. **All** reads the decision used are remembered: `Entity(id)`, `All`, `Matching`, and queries,
     overrides included. A read that is not remembered breaks the argument, as with `All()` today.
  2. All re-checks and the write happen in **one** atomic step. Checking query A, then letting another
     commit in, then checking query B gives no single instant *t*.
  3. The re-check asks the *same* question (§3.4, §3.5).
  4. The branch has no other inputs from the store. Data fetched outside Apia, such as an HTTP call or
     raw SQL outside an override, is not protected.
- **Opacity.** Between reads, a branch can see answers that were never true together. For example, it asks
  query A before another commit and query B after it. Such a branch is "doomed" and will go Stale at commit.
  Before that, it may hit an exception or take an odd path. NOrec validates after every read to prevent
  this ("Opacity is crucial for unmanaged … languages", §2.1). Apia would only check at commit. The
  likely effect is a spurious exception in a doomed use case, with the commit itself staying correct.
  This is my assessment, untested.

### 3.4 The branch's own staged writes (Apia-specific)

- Queries run through the branch memory, so an answer includes the branch's own staged changes
  (`StagedEntities.Overlay`).
- Suppose the re-run at commit uses the overlay *as it is at commit*. A branch asks, gets "count = 99"
  and stages a booking. At commit it gets 100 and goes Stale against itself. Every such branch would fail. This matches the reasoning `StagedEntities.Entity` already applies to a branch's own
  removals.
- **Options:**
  - **(a)** Snapshot the staged state when the query is asked, and re-run against the current store
    with that snapshot overlaid.
  - **(b)** Record and compare the answer against the committed state only. For that, the query runs a
    second time, without the overlay, when it is asked.
- (b) doubles the read-time cost. (a) costs a copy of the staging per query, which can be kept cheap if
  the staging is persistent or append-only.
- **Overrides:** an override that reads the database directly does not see the overlay in the first
  place. Its answer covers only the committed state, and so must its re-run.

### 3.5 Nondeterministic queries

- **Ordering:** the stores do not define an order.
  - `RamStore.All` enumerates a `ConcurrentDictionary`.
  - `FileStore` enumerates a deserialised `Dictionary`.
  - `PostgresStore` issues no `ORDER BY`.
  - Comparing answers in sequence order gives false Stale outcomes. Compare unordered results as
    multisets, or require queries to impose an order.
- **Time and randomness:** `DateTime.Now` or `Guid.NewGuid()` inside a query changes the answer on every
  run, so the branch goes Stale every time.
- **Paging and limits:** `Take(n)` without a total order gives a different page each run. With a total
  order, comparing the page is correct: the decision saw that page.
- **Floating point:** a sum of doubles can differ in its last bits when the summation order differs.
- **Partially consumed streams:** if a use case reads only the first element of an `IAsyncEnumerable`,
  remembering the full answer covers more than it read. That is safe but gives more false positives. Remembering the consumed
  prefix needs a deterministic order.
- **Captured variables:**
  - `Matching(x => x.N > min)` and record queries capture values. If `min`, or a mutable collection
    inside a query record, changes after the read, the re-run asks a *different* question. That can
    cause a false positive or, in principle, a missed change (§3.3, condition 3).
  - Fix: evaluate captured values into constants when the read is remembered.
  - Note that `CLAUDE.md` forbids reflection except for type inspection. Partially evaluating an
    expression tree with an `ExpressionVisitor` and `Compile` is not reflection in that sense, but it is
    worth confirming.

### 3.6 Value equality of results

- C# records only have *shallow* value equality. A record with a `List<T>` or an array compares that
  member by reference, so an answer that contains collections would never compare equal. Every branch
  that asked for it would go Stale, every time.
- There are three options. Require `IEquatable<T>` with deep semantics, or wrap answers in collections
  with structural equality. Or compare a canonical serialisation, for example sorted JSON or a 128- or
  256-bit hash of it.
- Hashing saves memory for large answers. There is a negligible but non-zero chance that a collision
  hides a change. **[design assessment]**
- **Memory:** if a branch remembers the answer to `All()` over a large type, it keeps the whole type in
  memory. Hash it, or prefer predicate validation for raw scans of entities (§4.2).
- **Stale payload:** `Stale` today names `Changed(type, id)`. A stale query has no id. `Stale` needs a
  second kind of entry that names the query, whose records print readably.

### 3.7 Validation and write must be one atomic step: how others do it

| System | How check-then-write is made atomic |
|---|---|
| Kung & Robinson serial validation | transaction number + validation + write phase in one critical section ([§4](https://www.eecs.harvard.edu/~htk/publication/1981-tods-kung-robinson.pdf)) |
| Silo | lock the write set first, then validate reads, then write and unlock ([§4.4](https://people.csail.mit.edu/stephentu/papers/silo.pdf)) |
| HyPer | "short exclusive critical section": draw the commit timestamp, validate, log ([§2.7](https://db.in.tum.de/~muehlbau/papers/mvcc.pdf)) |
| NOrec | global sequence lock, single committing writer ([§2.1](https://www.cs.rochester.edu/u/scott/papers/2010_ppopp_NOrec.pdf)) |
| Hekaton | end timestamp fixes the serialisation position, then validation, with commit dependencies ([§6.2.1](https://www.microsoft.com/en-us/research/wp-content/uploads/2013/06/Hekaton-Sigmod2013-final.pdf)) |
| Datomic | one serialised transaction pipeline ([docs](https://docs.datomic.com/transactions/transaction-functions.html)) |
| FoundationDB | resolvers check conflict ranges in commit-version order ([docs](https://apple.github.io/foundationdb/developer-guide.html)) |
| PostgreSQL | a database transaction, at SERIALIZABLE for predicate safety ([§13.2.3](https://www.postgresql.org/docs/current/transaction-iso.html)) |

- **Ram and File (single process):** a single asynchronous mutex per memory around "re-check
  everything, then write everything" is the Kung & Robinson critical section. The File store's per-type
  `SemaphoreSlim` is not enough, because a commit spans types.
- **An observation outside the question:** File writes one file per type in sequence, so a crash
  between two type files leaves a partial commit. The "all or nothing" of `StoreBranch` covers
  identification failures. It makes no promise about a crash.
- **Postgres:** the re-runs, the comparison and the writes must happen in **one** database transaction,
  with either:
  - **(i)** a global `pg_advisory_xact_lock` taken by every Apia commit. Transaction-level advisory
    locks "are automatically released at the end of the transaction"
    ([PostgreSQL docs §13.3.5](https://www.postgresql.org/docs/current/explicit-locking.html)). This
    serialises all Apia commits across processes. Writers outside Apia ignore it.
  - **(ii)** SERIALIZABLE isolation for that commit transaction (§3.8).

  Both options also need any override's SQL to run *on that transaction's connection*. Today an override
  receives only `IMemory` (`IAggregateOverride.Results(TQuery, IMemory)`), so a Postgres-specific way to
  reach the branch's session is required.

### 3.8 Would running the override inside a Postgres SERIALIZABLE transaction make SSI do the work?

There are two different readings, and both work, with different trade-offs.

**(A) The whole branch runs in one SERIALIZABLE transaction.**
- Every read of entities, every query and every override runs on it, from the first read to the commit.
  SSI then tracks the predicate reads itself through SIREAD index-range locks. That includes the reads of
  raw SQL overrides. Answer comparison and Apia's own version check become redundant
  ([Ports & Grittner 2012, §3, §5.2.1](https://vldb.org/pvldb/vol5/p1850_danrkports_vldb2012.pdf)).
- Marten supports this. `LightweightSerializableSessionAsync()` opens a session whose connection "is
  opened immediately and sticky throughout"
  ([Marten docs: Sessions](https://martendb.io/documents/sessions.html)).
- **Costs:**
  - One open connection and transaction per live branch. PostgreSQL advises against long
    "idle in transaction" sessions (§13.2.3).
  - A 40001 can surface on a read (§2.4), and an `IEntities` read has no `Stale` outcome to return. Apia
    would have to remember the failure and return `Stale` at `Commit`. The read itself still needs some
    value to return, so this probably means throwing or changing the API.
  - `Stale` can no longer name what changed.
  - Marten's jsonb predicates cause sequential scans if no index matches. Those take relation-level
    predicate locks, so any write to the table counts as a conflict.
  - Only writers that are also SERIALIZABLE are covered.

**(B) Only the commit section runs at SERIALIZABLE.**
- The branch's reads stay as they are, at READ COMMITTED, with answers remembered. At commit, Apia opens
  a short SERIALIZABLE transaction that re-asks every remembered read (override SQL included), compares,
  and writes. SSI makes the concurrent commit transactions serialisable among themselves. Answer
  equality then places each branch at its commit transaction's serialisation point. This is the §3.3
  argument with SSI providing the atomic step in place of a lock.
- **Advantages over (A):**
  - Short transactions.
  - Reads never throw.
  - `Stale` can still name the changed reads that the comparison found.
  - A 40001 during the commit section can be retried *internally*. Only validation and writing are
    repeated, never the use case, which fits GLOSSARY.md's "a memory never repeats a branch on its own".
    After a bounded number of retries, report `Stale`.
- **Costs:**
  - It still re-runs every query.
  - It inherits SSI's false 40001s from relation-level locks on sequential scans, mitigated by
    indexes: B-tree computed indexes, or GIN since PostgreSQL 11.
- This combination is my derivation from the cited mechanisms. I found no source describing it.

---

## 4. Evaluation for Apia

### 4.1 Prerequisite for every candidate: an atomic commit section

None of the options below is sound while check and write are separate steps. The existing id-version
check is not sound today either (§0).

- **Ram/File:** a per-memory async mutex around the commit's checks and writes.
- **Postgres:** one transaction that holds the checks and the writes. Either use Marten optimistic
  concurrency with expected versions for the id reads
  ([Marten docs](https://martendb.io/documents/concurrency.html)), or re-read inside the transaction
  under (i) or (ii) of §3.7.

### 4.2 The candidates

**A. Answer comparison**, as decided, with the guards in §3.

| Backend | What it needs |
|---|---|
| Ram | commit mutex; per-type commit counters as the fast path |
| File | the same, single process; re-runs are costly (full file read per type) |
| Postgres | commit transaction with advisory lock (i) or SERIALIZABLE (ii); overrides on the branch's connection |

Library requirements: remembered (query, answer, staged snapshot) tuples; canonical answer equality;
captured values frozen; a new stale-entry kind. Precision is the highest of the optimistic options
(§3.2). Cost: every query runs a second time if one of its types changed since it was asked. The use-case
API stays the same. The query contract gets stricter: results must be deterministic and comparable.

**B. Predicate validation** (precision locking, HyPer-style).
- Remember `(type, predicate)` for each `Matching` (and `true` for `All`), with captured values frozen.
  At commit, test the before and after images of entities written by other branches since this branch
  started against those predicates.
- **Backends:**
  - Ram and File: easy. Keep an in-process log of committed write sets with commit sequence numbers.
  - Postgres: hard. It needs a change-log table written inside every commit transaction. Deletes leave
    nothing behind in the document table, and processes outside Apia bypass the log.
  - Bound the log. If it no longer reaches back to a branch's start, go Stale (Kung & Robinson §3.3).
    Abandoned branches (`IBranch` has no dispose) make "oldest active branch" unknowable, so the bound
    has to be by size or age.
- **Overrides:** they are opaque. They must declare their conditions, or fall back to answer comparison.
- **Default-implementation queries:** covered for free, because their reads of entities are recorded
  underneath.
- **Precision:** entity-level, so it produces more false positives than A on aggregates.
- **Cost:** validation is proportional to concurrent writes, independent of data size (HyPer §2.3). It is
  better than A for big scans and needs no value equality.
- The API stays the same.

**C. Delegate to Postgres SERIALIZABLE for the whole branch** (§3.8 A).
- Postgres only. Ram and File still need A or B, so behaviour differs between backends.
- Needs a serializable session per branch, overrides on that session, 40001 mapped to Stale, and the
  read-time failure problem handled.
- Precision: SSI with page-level or relation-level granularity.
- Cost: long transactions, one connection per branch.
- The read path may have to throw, so the API changes slightly.

**D. Materialise the conflict / aggregate boundaries** (§2.8, §2.11).
- Works on all backends with only §4.1.
- Precision is exact and cost is minimal.
- The burden falls on domain modelling. It does not protect a query that a use-case author forgot to
  materialise.
- The API stays the same. This is a guideline for domain modelling.

**E. Pessimistic predicate or next-key locks** (§2.1, §2.3).
- Ram and File only, in theory: an in-process predicate lock manager. PostgreSQL has no gap locks, and
  `SELECT FOR UPDATE` locks only existing rows.
- Conflicts with the optimistic `Stale` contract. Blocking and deadlocks become possible. Not
  recommended.

**F. Serialised transactor with commit-time functions** (Datomic, Calvin).
- Exact, but the decision has to move into a function run at commit. That changes the API. Not
  recommended.

**G. Escrow / CRDTs** (§2.7, §2.12). Domain-specific. They cannot express uniqueness or caps. Not a
general mechanism.

### 4.3 Comparison

| Candidate | Ram | File | Postgres | Precision | Main cost | Library needs | Use-case API |
|---|---|---|---|---|---|---|---|
| A. Answer comparison | yes | yes (costly re-reads) | yes (lock or SERIALIZABLE commit tx; overrides on branch connection) | answer-level (best optimistic) | re-run every changed query; commit section grows | atomic commit; comparable, deterministic answers; staged snapshot; frozen captures | unchanged (query contract tightened) |
| B. Predicate validation | yes | yes | hard (change log) | entity-level | log retention; predicate evaluation per concurrent write | atomic commit; write log; frozen captures; override conditions | unchanged |
| C. PG SERIALIZABLE, whole branch | — | — | yes | SSI (page/relation granularity; non-cycle false positives) | long transactions, connection per branch, retries | serializable session per branch; 40001 → Stale; override plumbing | read may throw |
| A+(ii) SERIALIZABLE commit section | — | — | yes | answer-level, plus SSI false positives in the short window | re-runs; occasional internal retry | as A, plus 40001 retry of the commit section | unchanged |
| D. Materialise conflict | yes | yes | yes | exact | domain modelling effort | atomic commit only | unchanged |
| E. Predicate / next-key locks | possible | possible | no | predicate / index range | blocking, deadlocks | lock manager | changes semantics |
| F. Serialised transactor + functions | possible | possible | possible | exact | serial throughput | function-shipping model | changes |
| G. Escrow / CRDT | special cases | special cases | special cases | exact for the cases it fits | typed stores | per data type | changes |

### 4.4 Recommendation

1. **Fix atomicity first.** This is the only step every option shares, and it closes a bug that exists
   today.
   - Ram/File: one async commit mutex per memory, covering re-checks and writes.
   - Postgres: one transaction holding the checks and the writes, started with
     `pg_advisory_xact_lock`. Optionally also turn on Marten's expected-version check for the id reads.
2. **Keep answer comparison as the contract.** GLOSSARY.md already says a branch goes Stale if it "asked
   a query whose answer would now be different".
   - It is sound: value-based validation, the §3.3 argument.
   - It is the most precise optimistic option.
   - It is the only option that treats overrides the same way as everything else.
   - Implement it with the guards from §3:
     - Compare answers as canonical multisets, or in an order the query imposes.
     - Use deep equality or a canonical hash.
     - Freeze captured values.
     - Run the query again against the staged snapshot taken when it was asked.
     - Add a new `Stale` entry that names the query.
     - Add the fast path with a commit counter per type, so that untouched types are never queried again.
3. **Postgres:** start with the advisory-lock commit transaction from §3.7 (i). Its semantics are
   identical to Ram/File, so the backend contract tests stay common.
   - If one global commit lock becomes a throughput problem, move to the SERIALIZABLE commit section
     (§3.8 B) with internal retry.
   - Do not adopt whole-branch SERIALIZABLE (C) as the default. It needs long transactions, its reads can
     fail, and `Stale` loses its detail.
   - Either way, overrides need a Postgres-specific route to the branch's session.
4. **Document materialising the conflict** (§2.8) as the preferred modelling for hot invariants, such as
   seat counts or unique names. It costs one entity read and write, never re-runs a scan, and gives
   exact precision.
5. **Keep predicate validation (B) as a later optimisation** for raw `Matching`/`All` reads in Ram/File,
   if re-running large scans shows up in profiles. It replaces re-execution cost with log-scan cost, but
   it cannot cover overrides without declared conditions.

**Trade-offs accepted with this recommendation:**
- Commits run one after another, in the process or, on Postgres, across processes.
- A commit takes longer the more it costs to run the queries again whose types changed.
- Query authors must keep queries deterministic and results comparable.
- Writers outside Apia are not protected under the advisory-lock variant. The SERIALIZABLE variant
  protects against them only if they also run at SERIALIZABLE.

---

## Sources

Primary sources read for these notes, with the sections used:

- Berenson, Bernstein, Gray, Melton, O'Neil, O'Neil. *A Critique of ANSI SQL Isolation Levels.* SIGMOD 1995. https://arxiv.org/pdf/cs/0701157 (§2 P3, §4 A5B)
- Eswaran, Gray, Lorie, Traiger. *The Notions of Consistency and Predicate Locks in a Database System.* CACM 19(11):624–633, 1976. https://www.csd.uoc.gr/~hy460/pdf/p624-eswaran.pdf
- Kung, Robinson. *On Optimistic Methods for Concurrency Control.* ACM TODS 6(2):213–226, 1981. https://www.eecs.harvard.edu/~htk/publication/1981-tods-kung-robinson.pdf (§3.1, §3.3, §4)
- Mohan. *ARIES/KVL: A Key-Value Locking Method for Concurrency Control of Multiaction Transactions Operating on B-Tree Indexes.* VLDB 1990. https://www.vldb.org/conf/1990/P392.PDF
- O'Neil. *The Escrow Transactional Method.* ACM TODS 11(4):405–430, 1986. https://www.cs.umb.edu/~poneil/EscrowTM.pdf (§1.4)
- Fekete, Liarokapis, O'Neil, O'Neil, Shasha. *Making Snapshot Isolation Serializable.* ACM TODS 30(2):492–528, 2005. (§5.1–5.2)
- Dalessandro, Spear, Scott. *NOrec: Streamlining STM by Abolishing Ownership Records.* PPoPP 2010. https://www.cs.rochester.edu/u/scott/papers/2010_ppopp_NOrec.pdf (§2.1)
- Larson, Blanas, Diaconu, Freedman, Patel, Zwilling. *High-Performance Concurrency Control Mechanisms for Main-Memory Databases.* PVLDB 5(4), 2011. https://vldb.org/pvldb/vol5/p298_per-akelarson_vldb2012.pdf (§1, §3, §5.1)
- Diaconu et al. *Hekaton: SQL Server's Memory-Optimized OLTP Engine.* SIGMOD 2013. https://www.microsoft.com/en-us/research/wp-content/uploads/2013/06/Hekaton-Sigmod2013-final.pdf (§6.2.1)
- Microsoft Learn. *Transactions with Memory-Optimized Tables.* https://learn.microsoft.com/en-us/sql/relational-databases/in-memory-oltp/transactions-with-memory-optimized-tables
- Tu, Zheng, Kohler, Liskov, Madden. *Speedy Transactions in Multicore In-Memory Databases.* SOSP 2013. https://people.csail.mit.edu/stephentu/papers/silo.pdf (§4.4, §4.6)
- Thomson, Diamond, Weng, Ren, Shao, Abadi. *Calvin: Fast Distributed Transactions for Partitioned Database Systems.* SIGMOD 2012. http://cs.yale.edu/homes/thomson/publications/calvin-sigmod12.pdf (§3.2.1)
- Ports, Grittner. *Serializable Snapshot Isolation in PostgreSQL.* PVLDB 5(12), 2012. https://vldb.org/pvldb/vol5/p1850_danrkports_vldb2012.pdf (§3, §5.2.1, §5.4, §7, §9)
- Neumann, Mühlbauer, Kemper. *Fast Serializable Multi-Version Concurrency Control for Main-Memory Database Systems.* SIGMOD 2015. https://db.in.tum.de/~muehlbau/papers/mvcc.pdf (§2.3, §2.7)
- Shapiro, Preguiça, Baquero, Zawirski. *Conflict-free Replicated Data Types.* SSS 2011, LNCS 6976. https://www.cs.tufts.edu/~nr/cs257/archive/marc-shapiro/CRDTs_SSS-2011.pdf
- Bailis, Fekete, Franklin, Ghodsi, Hellerstein, Stoica. *Coordination Avoidance in Database Systems.* PVLDB 8(3), 2014. https://arxiv.org/pdf/1402.2237 (§5)
- Vernon. *Effective Aggregate Design, Part I.* 2011. https://www.dddcommunity.org/wp-content/uploads/files/pdf_articles/Vernon_2011_1.pdf
- PostgreSQL documentation: §13.2.3 https://www.postgresql.org/docs/current/transaction-iso.html ; §13.3.5 https://www.postgresql.org/docs/current/explicit-locking.html ; PostgreSQL 11 release notes https://www.postgresql.org/docs/release/11.0/
- MySQL 8.4 Reference Manual: §17.7.1 https://dev.mysql.com/doc/refman/8.4/en/innodb-locking.html ; §17.7.4 https://dev.mysql.com/doc/refman/8.4/en/innodb-next-key-locking.html
- FoundationDB Developer Guide. https://apple.github.io/foundationdb/developer-guide.html
- Datomic documentation: https://docs.datomic.com/transactions/transaction-functions.html ; https://docs.datomic.com/transactions/acid.html
- Amazon DynamoDB: https://docs.aws.amazon.com/amazondynamodb/latest/APIReference/API_TransactWriteItems.html ; https://docs.aws.amazon.com/amazondynamodb/latest/developerguide/transaction-apis.html
- Marten documentation: https://martendb.io/documents/sessions.html ; https://martendb.io/documents/concurrency.html

Cited but not read in full (marked **[unverified]** where used):
- Cahill, Röhm, Fekete. *Serializable Isolation for Snapshot Databases.* SIGMOD 2008, pp. 729–738.
- Jordan, Banerjee, Batman. *Precision Locks.* SIGMOD 1981, pp. 143–147.
- Härder. *Observations on optimistic concurrency control schemes.* Information Systems 9(2):111–120, 1984.
- Evans. *Domain-Driven Design.* Addison-Wesley, 2003, ch. 6.
