# Query execution

Once `SqlEngine` recognizes a `SELECT`, it reads table rows into memory and applies the supported operations.

## Single-table query

```sql
SELECT name FROM students WHERE year >= 2 ORDER BY name LIMIT 10;
```

The engine filters matching rows, sorts them, keeps at most ten, and projects the `name` column. A query without `WHERE` scans all rows. Index declarations are not used.

## Inner join

The supported inner join uses nested loops: for each row in the first table, compare it with rows from the second table using the equality specified by `ON`. Matching row contexts are combined.

```sql
SELECT students.name, enrollments.course
FROM students
INNER JOIN enrollments ON students.id = enrollments.student_id;
```

This is simple to understand but may be slow as tables grow. Only one join is supported.

## Aggregates

One aggregate expression can be returned per query:

```sql
SELECT COUNT(*) FROM enrollments;
SELECT SUM(credits) FROM enrollments;
```

`COUNT(*)` counts result rows. `COUNT(column)` counts non-NULL values. Numeric aggregates require numeric values. Grouped aggregates are not implemented.

## Result output

The engine builds column labels and rows, then the CLI prints them as a plain ` | ` separated table. It does not yet format column widths or provide machine-readable output formats.
