# SQL parser

The parser is intentionally small and is not a complete SQL parser. Its job is to recognize only the statements this project supports.

## Input handling

`SqlEngine.SplitStatements` scans the input one character at a time. A semicolon ends a statement only when it is outside a single-quoted string. Doubled apostrophes inside a string are kept together, and `--` line comments are skipped.

For example:

```sql
INSERT INTO notes VALUES (1, 'first; still one string'); -- this is a comment
SELECT * FROM notes;
```

This input has two SQL statements, not three.

## Command recognition

The engine uses focused regular expressions for top-level command shapes and helper code for comma-separated values, literals, and conditions. This is easier to study than a parser generator, but it does not understand arbitrary SQL grammar.

Supported shapes include:

```text
CREATE DATABASE name
CREATE TABLE name (column type, ...)
INSERT INTO table [(columns)] VALUES (values)
SELECT projection FROM table [INNER JOIN ...] [WHERE ...] [ORDER BY ...] [LIMIT n]
CREATE INDEX name ON table (column)
```

Each statement must end in a semicolon when run from the CLI or as a script. SQL keywords are case-insensitive. Identifiers use letters, digits, and underscores, and start with a letter or underscore.

## Known boundaries

The current recognizers do not build a general-purpose syntax tree. `OR`, nested expressions, table aliases, multiple joins, `GROUP BY`, and most SQL commands are rejected. An error is preferable to silently pretending that unsupported syntax worked.

If you change grammar, add a focused test, update the [feature matrix](../README.md#features-and-sql-support), docs, and relevant runnable examples.
