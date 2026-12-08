# SQL basics in UrsDBEngine

SQL is a language for describing operations on structured data. This guide uses the small subset implemented by UrsDBEngine, not the full SQL standard.

## Database and table

```sql
CREATE DATABASE college;
CREATE TABLE students (id INTEGER, name TEXT, year INTEGER);
```

Supported column types: `INTEGER`, `TEXT`, and `VARCHAR(n)`. `INT` is also accepted as an integer alias. `VARCHAR(n)` is stored as text; its length is not checked. There are no primary-key, unique, or not-null constraints yet.

## Insert and select

```sql
INSERT INTO students VALUES (1, 'Ari', 1);
INSERT INTO students (id, name) VALUES (2, 'Mina');
SELECT * FROM students;
SELECT name, year AS study_year FROM students;
```

An omitted insert column is set to `NULL`. SQL text values use single quotes; double-quoted strings are not supported. An apostrophe inside a string is written twice, for example `'O''Brien'`.

## Filter, sort, and limit

```sql
SELECT name FROM students WHERE year >= 2 AND name != 'Ari' ORDER BY name DESC LIMIT 5;
```

Supported comparisons: `=`, `!=`, `<>`, `<`, `>`, `<=`, `>=`. Multiple conditions can be connected with `AND`; `OR` and parentheses are not implemented.

## Inner join

One inner join is supported. Qualify both sides of the `ON` equality and qualify duplicate column names:

```sql
SELECT students.name, enrollments.course
FROM students
INNER JOIN enrollments ON students.id = enrollments.student_id;
```

Table aliases and joins with more than two tables are not supported.

## Aggregates

Use one aggregate expression in a query:

```sql
SELECT COUNT(*) FROM students;
SELECT AVG(year) FROM students;
```

Supported functions are `COUNT`, `SUM`, `AVG`, `MIN`, and `MAX`. `GROUP BY` and mixing aggregate and ordinary output columns are not supported.

## Index declaration

```sql
CREATE INDEX idx_students_year ON students (year);
```

This checks the table and column and records the declaration in JSON. It does not create an access path or make queries faster.

Every statement must end with `;`. A line beginning with `--` is a comment. See [`examples/`](../examples/) for runnable practice.
