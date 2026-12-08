# Transactions

A transaction groups database changes. If you commit, the changes are saved; if you roll back, the engine restores the state from when the transaction began.

## Try a transaction

First select a database and create a table with a row. Then run:

```sql
BEGIN;
UPDATE students SET year = 4 WHERE id = 1;
SELECT year FROM students WHERE id = 1;
ROLLBACK;
SELECT year FROM students WHERE id = 1;
```

The first query inside the transaction sees `4`. After `ROLLBACK`, the row has its earlier value.

To keep a change instead, use `COMMIT`:

```sql
BEGIN TRANSACTION;
UPDATE students SET year = 4 WHERE id = 1;
COMMIT TRANSACTION;
```

The engine accepts `BEGIN` or `BEGIN TRANSACTION`, `COMMIT` or `COMMIT TRANSACTION`, and `ROLLBACK` or `ROLLBACK TRANSACTION`.

## How it works in this learning engine

1. `BEGIN` copies the selected database into an in-memory snapshot.
2. Table and row changes modify the current in-memory copy; they are not saved to JSON yet.
3. `COMMIT` writes the updated database through a temporary file and replaces its JSON file.
4. `ROLLBACK` restores the saved in-memory snapshot and discards uncommitted changes.

Create/drop table, create/drop index, insert, update, and delete can run inside a transaction. Creating, selecting, or dropping a database is rejected while a transaction is active.

## Important limitations

This is a transaction learning feature, not a fully ACID database manager:

- The transaction state belongs to one `SqlEngine` instance. Another process or engine instance is not coordinated and can read old data or overwrite committed data.
- There is no transaction owner, transaction-level isolation between concurrent callers, write-ahead log, or crash-recovery mechanism.
- Reads through the same engine instance see its uncommitted changes.
- A SQL error does not automatically roll back the transaction. If the caller later commits, earlier successful statements in that transaction are saved.
- A failed commit reports a storage error and restores the in-memory snapshot when the underlying save fails.
- A transaction cannot span a process restart.

Back up data you need. Do not rely on this feature for production or concurrent workloads. See [storage engine](storage-engine.md) for the JSON write process.
