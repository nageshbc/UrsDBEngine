# Query execution

After `SqlEngine` recognizes a `SELECT`, it reads table rows into memory and applies the requested operations. The implementation is designed for learning and is not a cost-based optimizer.

## Filters and indexes

```sql
CREATE INDEX idx_students_year ON students (year);
SELECT name FROM students WHERE year = 2 AND name != 'Jon';
```

For a simple equality condition on an indexed column of the first table, the engine looks up candidate row positions in the index. It then evaluates the full `WHERE` condition on those candidates. `OR`, range comparisons, and predicates without a usable index scan the table. `UPDATE` and `DELETE` evaluate their optional filters across the table and rebuild indexes after changing rows.

## Inner join

The supported inner join uses nested loops: for every candidate row in the first table, it compares rows from the second table using the qualified equality in `ON`. Matching row contexts are combined:

```sql
SELECT students.name, enrollments.course
FROM students
INNER JOIN enrollments ON students.id = enrollments.student_id;
```

Only one join is supported. There is no join-order selection or index-assisted join.

## Grouping and aggregates

Rows that pass `WHERE` are grouped by their selected `GROUP BY` column values. The engine calculates each aggregate for every group, filters groups with `HAVING`, then applies `ORDER BY` and `LIMIT`:

```sql
SELECT course, COUNT(*) AS enrollment_count, SUM(credits) AS total_credits
FROM enrollments
GROUP BY course
HAVING COUNT(*) > 1
ORDER BY course;
```

`COUNT(*)` counts rows; `COUNT(column)` counts non-NULL values. `SUM`, `AVG`, `MIN`, and `MAX` require numeric values. A query may contain multiple aggregates. A selected non-aggregate column must appear in `GROUP BY`. The parser only accepts the documented condition and grouping forms.

## Projection and result output

After filtering and grouping, the engine selects requested columns and aliases. The CLI prints results as ` | `-separated rows, displaying null values as `NULL`. It does not format column widths or provide separate CSV/JSON output modes. The MCP tool returns the result as JSON text.

## Cost and scale

The engine materializes rows and join results in memory. An inner join uses nested loops, and mutations save a complete JSON document. These choices make the code easier to follow but are not suitable for large or production databases.
