# Transactions

Transactions group changes so an application can treat them as one unit. Production databases commonly provide commands such as `BEGIN`, `COMMIT`, and `ROLLBACK`.

## Current behavior

UrsDBEngine does **not** support transactions. Each successful `INSERT` is saved immediately as a JSON file. There is no `BEGIN`, `COMMIT`, `ROLLBACK`, isolation level, lock manager, or undo log.

If a later statement in a script fails, earlier successful statements remain saved. Script mode reports an error and exits with a non-zero status, but it does not undo earlier work.

## Why transactions need more design

A correct implementation needs to define atomicity (all or none), visibility of intermediate changes, behavior for concurrent clients, and what happens after a process or machine stops unexpectedly. Replacing a JSON file is not a complete transaction system.

Never assume a series of statements is atomic. Keep backups of data you need.
