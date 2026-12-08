# Indexing

An index is an auxiliary structure that can help a database find rows without scanning every row. Many production databases use balanced trees or hash-based structures for this purpose.

## What this version does

UrsDBEngine accepts and validates an index declaration:

```sql
CREATE INDEX idx_students_year ON students (year);
```

The database JSON records the index name and column. This is an educational placeholder only: current `SELECT` execution still checks rows one by one. Creating an index does not improve performance or change query results.

## Why document a partial feature?

It gives learners a concrete place to begin when exploring how indexes relate to query execution, while keeping the limitation visible. A real index needs maintenance on inserts, a persistent representation, lookup logic, and correctness tests that compare indexed and full-scan results.

## Not supported yet

- Unique or primary-key indexes.
- Multiple columns in one index.
- Index-based query planning or performance guarantees.
- Dropping or rebuilding an index.

See [query-execution.md](query-execution.md) and the [roadmap](../README.md#development-roadmap) before proposing a full index implementation.
