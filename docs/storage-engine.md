# Storage engine

UrsDBEngine stores each database as a JSON document. The default directory is `data\` under the process working directory; `--data-dir PATH` changes it.

For a database named `college`, the engine writes `college.json`. The file includes tables, column definitions, row values, and index-declaration metadata. Text values remain readable in a text editor.

## Write flow

1. A SQL write changes the in-memory database model.
2. `JsonDatabaseStore` serializes the whole database to a temporary `.tmp` file.
3. The temporary file replaces the database JSON file.

This simple approach is useful for learning, but it rewrites the database document for each write statement. It does not guarantee crash recovery or coordinate multiple processes writing at once.

## Values and types

Rows are represented as dictionaries keyed by column name. Values are stored as strings or `NULL`; integer columns validate values during insert. The model does not yet enforce keys, foreign keys, text lengths, or required values.

## Safe handling

Do not use the MVP for valuable or sensitive data. Back up files manually. Do not edit a JSON database while the engine is running. Malformed files may not be recoverable.

## Future learning steps

A page-oriented file format, write-ahead log, buffer pool, checksums, and recovery protocol would each be separate engineering projects. They are roadmap ideas, not implemented features.
