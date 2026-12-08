# Indexing

An index is an extra data structure that helps a database find rows without checking every row. UrsDBEngine implements a simple single-column equality index to demonstrate that idea.

## Create and use an index

```sql
CREATE INDEX idx_students_year ON students (year);
SELECT name FROM students WHERE year = 2;
```

The `SELECT` result message identifies the index when the engine uses it, for example:

```text
1 row(s) returned (index idx_students_year).
```

Index lookup is used for a simple equality condition on an indexed column of the query's first table. The engine still checks the full `WHERE` condition on candidate rows. Other predicates, including ranges (`year >= 2`), and conditions joined with `OR` use a table scan. An index is not a general query optimizer.

## How it stays correct

The JSON database records index definitions and entries. The engine rebuilds entries when opening a database and after inserts, updates, or deletes. Entries point to row positions, so rebuilding is needed when rows move. Index lookup returns the same rows as a scan for supported equality conditions.

Create a second index on a different column if needed; each index covers one column:

```sql
CREATE INDEX idx_students_name ON students (name);
DROP INDEX idx_students_name;
```

Index names must be unique within the selected database. `DROP INDEX` takes an index name, without a table name.

## Limitations

- Indexes support equality lookup, not range scans or multi-column lookup.
- There is no `EXPLAIN` or cost-based planner.
- Every row change rebuilds the table's indexes, so writes can be expensive.
- Indexes do not make a large JSON database a production storage engine.

See [query execution](query-execution.md) for how the engine chooses indexed candidates.
