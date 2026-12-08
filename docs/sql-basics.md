# SQL basics in UrsDBEngine

SQL is a language for describing operations on structured data. This guide covers the small dialect implemented by UrsDBEngine, not the full SQL standard. Every CLI or script statement must end with `;`.

## Database, table, and columns

```sql
CREATE DATABASE college;
CREATE TABLE students (id INTEGER, name TEXT, year INTEGER);
```

`CREATE DATABASE` also selects the new database. Use `USE college;` to select an existing one. Supported column types are `INTEGER`, `INT` (an alias for `INTEGER`), `TEXT`, and `VARCHAR(n)`. `VARCHAR(n)` is stored as text and its length is not enforced. There are no primary-key, unique, or not-null constraints.

## Insert and read

```sql
INSERT INTO students VALUES (1, 'Ari', 1);
INSERT INTO students (id, name) VALUES (2, 'Mina');
SELECT * FROM students;
SELECT name, year AS study_year FROM students ORDER BY year;
```

If an insert omits a column, that value is `NULL`. SQL text values use single quotes; double-quoted strings are not supported. An apostrophe inside a string is written twice, for example `'O''Brien'`. Integer columns accept whole-number values and reject non-integers.

## Filter, sort, and limit

```sql
SELECT name FROM students
WHERE (year >= 2 AND name != 'Jon') OR name IS NULL
ORDER BY name DESC
LIMIT 5;
```

Comparisons are `=`, `!=`, `<>`, `<`, `>`, `<=`, and `>=`. Conditions can use `AND`, `OR`, parentheses, `IS NULL`, and `IS NOT NULL`; `AND` binds more tightly than `OR`. Compare a column with a literal value. `ORDER BY` accepts a column (or selected alias) and optional `ASC`/`DESC`; `LIMIT` accepts a non-negative integer.

## Change and remove rows

```sql
UPDATE students SET year = 3 WHERE id = 2;
DELETE FROM students WHERE name IS NULL;
```

`WHERE` is optional for both commands. Without it, every row in the named table is updated or deleted. Assignments use literal values; expressions such as `year = year + 1` are not supported.

## Inner join

One inner join is supported. Qualify both sides of the `ON` equality and qualify duplicate column names:

```sql
SELECT students.name, enrollments.course
FROM students
INNER JOIN enrollments ON students.id = enrollments.student_id;
```

Table aliases and joins with more than two tables are not supported.

## Aggregates, grouping, and HAVING

```sql
SELECT course, COUNT(*) AS students, SUM(credits) AS total_credits
FROM enrollments
GROUP BY course
HAVING COUNT(*) > 1
ORDER BY course;
```

`COUNT(*)`, `COUNT(column)`, `SUM`, `AVG`, `MIN`, and `MAX` are supported. You can select multiple aggregate expressions. `SUM`, `AVG`, `MIN`, and `MAX` require numeric values. When using `GROUP BY`, every selected non-aggregate column must appear in the grouping list. `HAVING` conditions support comparisons combined with `AND`/`OR`; an aggregate used there must also appear in `SELECT`.

## Indexes and dropping objects

```sql
CREATE INDEX idx_students_year ON students (year);
SELECT name FROM students WHERE year = 2;
DROP INDEX idx_students_year;
DROP TABLE IF EXISTS old_students;
DROP DATABASE IF EXISTS old_college;
```

An index can accelerate equality filtering on its indexed column. Range predicates and other conditions still scan rows. Dropping a table or database removes it from the selected local data directory.

## Transactions

```sql
BEGIN;
UPDATE students SET year = 4 WHERE id = 1;
ROLLBACK;
```

`BEGIN [TRANSACTION]`, `COMMIT [TRANSACTION]`, and `ROLLBACK [TRANSACTION]` are supported. A transaction keeps a snapshot in memory, defers saves until commit, and restores the snapshot on rollback. This is a learning implementation scoped to one engine instance; it is not a full database transaction manager. See [transactions](transactions.md) for limitations.

## Comments and examples

A line starting with `--` is ignored. See [`examples/`](../examples/) for runnable college-data lessons, including update/delete, grouping, indexes, and transactions.
