# SQL parser

The parser recognizes a deliberately small set of SQL statement shapes. It is not a full SQL grammar or a standards-compliant parser. Unsupported or malformed input should return a SQL error rather than appear to succeed.

## Input handling

`SqlEngine.SplitStatements` scans the input and splits on semicolons outside single-quoted strings. Doubled apostrophes inside a string are preserved, and `--` comments are skipped:

```sql
INSERT INTO notes VALUES (1, 'first; still one string'); -- comment
SELECT * FROM notes;
```

That script contains two SQL statements. SQL keywords are case-insensitive. Identifiers use letters, digits, or underscores and start with a letter or underscore.

## Recognized statement families

```text
CREATE DATABASE name
USE name
DROP DATABASE [IF EXISTS] name
CREATE TABLE name (column type, ...)
DROP TABLE [IF EXISTS] name
INSERT INTO table [(columns)] VALUES (values)
UPDATE table SET column = value [, ...] [WHERE condition]
DELETE FROM table [WHERE condition]
CREATE INDEX name ON table (column)
DROP INDEX name
SELECT ... FROM table [INNER JOIN ... ON ...] [WHERE ...]
       [GROUP BY ...] [HAVING ...] [ORDER BY ...] [LIMIT n]
BEGIN [TRANSACTION] | COMMIT [TRANSACTION] | ROLLBACK [TRANSACTION]
```

`SELECT` supports projections, aliases, one inner join, conditions, grouping, aggregates, sorting, limits, and equality index lookup as documented in [SQL basics](sql-basics.md). Conditions can use comparisons, `AND`, `OR`, parentheses, and `IS [NOT] NULL`.

## How it is implemented

Top-level statement shapes use compiled regular expressions. Helper routines split comma-separated lists and Boolean terms while respecting strings and parentheses. The engine validates references against the active database schema before accessing table rows.

This design keeps the project approachable, but it does not build a general syntax tree and cannot safely accept arbitrary SQL. Table aliases, multiple joins, expressions in assignments, subqueries, and many SQL clauses are outside the dialect.

When grammar changes, add focused tests, update the [README feature matrix](../README.md#features-and-sql-support), revise the relevant guide, and provide a runnable example.
