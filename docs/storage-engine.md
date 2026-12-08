# Storage engine

UrsDBEngine stores each database as a JSON document. The default directory is `data\` under the process working directory; `--data-dir PATH` changes it.

For a database named `college`, the engine writes `college.json`. The file includes tables, column definitions, row values, and index definitions and entries. Text values remain readable in a text editor. The engine rebuilds index entries when loading the database.

## Write flow

1. A SQL write changes the in-memory database model and rebuilds indexes affected by row changes.
2. `JsonDatabaseStore` serializes the whole database to a temporary `.tmp` file.
3. The stream is flushed to disk and the temporary file replaces the database JSON file.

This simple approach is useful for learning, but it rewrites the whole database document for each write statement. It does not provide a write-ahead log, guaranteed crash recovery, or coordination between multiple processes writing at once.

## Transactions and persistence

Outside a transaction, each successful write statement saves the database. Inside a transaction, changes remain in the selected engine's memory until `COMMIT`; `ROLLBACK` restores an in-memory copy from the start of the transaction. A commit uses the same temporary-file replacement process. This does not coordinate another engine instance and is not a full database transaction manager; see [transactions](transactions.md).

## Values and types

Rows are represented as dictionaries keyed by column name. Values are stored as strings or `NULL`; integer columns validate values during insert and update. The model does not enforce keys, foreign keys, text lengths, or required values.

## Safe handling

Do not use UrsDBEngine for valuable or sensitive data. Back up files manually. Do not edit a JSON database while the engine is running. Malformed files may not be recoverable.

## Future learning steps

A page-oriented file format, write-ahead log, buffer pool, checksums, and recovery protocol would each be separate engineering projects. They are roadmap ideas, not implemented features.
