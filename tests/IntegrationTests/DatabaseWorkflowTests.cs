using UrsDBEngine.Engine;

namespace UrsDBEngine.IntegrationTests;

public sealed class DatabaseWorkflowTests : IDisposable
{
    private readonly string dataDirectory = Path.Combine(Path.GetTempPath(), "ursdb-tests-" + Guid.NewGuid().ToString("N"));
    private readonly SqlEngine engine;

    public DatabaseWorkflowTests()
    {
        engine = new SqlEngine(dataDirectory);
    }

    [Fact]
    public void CreatesInsertsFiltersOrdersAndPersistsRows()
    {
        engine.Execute("CREATE DATABASE college");
        engine.Execute("CREATE TABLE students (id INTEGER, name TEXT, year INTEGER)");
        engine.Execute("INSERT INTO students VALUES (2, 'Ria', 2)");
        engine.Execute("INSERT INTO students VALUES (1, 'Ari', 1)");

        var result = engine.Execute("SELECT name, year FROM students WHERE year >= 2 ORDER BY name");
        var reopened = new SqlEngine(dataDirectory);
        reopened.Execute("USE college");
        var persisted = reopened.Execute("SELECT id FROM students ORDER BY id");

        Assert.Equal(["name", "year"], result.Columns);
        Assert.Equal(["Ria", "2"], result.Rows[0]);
        Assert.Equal(["1", "2"], persisted.Rows.Select(row => row[0]));
    }

    [Fact]
    public void SupportsInnerJoinAndAggregateQueries()
    {
        engine.Execute("CREATE DATABASE college");
        engine.Execute("CREATE TABLE students (id INTEGER, name TEXT)");
        engine.Execute("CREATE TABLE enrollments (student_id INTEGER, course TEXT, credits INTEGER)");
        engine.Execute("INSERT INTO students VALUES (1, 'Mina')");
        engine.Execute("INSERT INTO enrollments VALUES (1, 'Databases', 4)");
        engine.Execute("INSERT INTO enrollments VALUES (1, 'Networks', 3)");

        var joined = engine.Execute("SELECT students.name, enrollments.course FROM students INNER JOIN enrollments ON students.id = enrollments.student_id ORDER BY enrollments.course");
        var aggregate = engine.Execute("SELECT SUM(credits) FROM enrollments");

        Assert.Equal(2, joined.Rows.Count);
        Assert.Equal(["Mina", "Databases"], joined.Rows[0]);
        Assert.Equal(["7"], aggregate.Rows[0]);
    }

    [Fact]
    public void RejectsNonIntegerValuesForIntegerColumns()
    {
        engine.Execute("CREATE DATABASE college");
        engine.Execute("CREATE TABLE students (id INTEGER)");

        Assert.Throws<SqlException>(() => engine.Execute("INSERT INTO students VALUES ('not-a-number')"));
    }

    [Fact]
    public void UpdatesDeletesAndSupportsBooleanAndNullConditions()
    {
        engine.Execute("CREATE DATABASE college");
        engine.Execute("CREATE TABLE students (id INTEGER, name TEXT, year INTEGER)");
        engine.Execute("INSERT INTO students VALUES (1, 'Ari', 1)");
        engine.Execute("INSERT INTO students VALUES (2, 'Mina', 2)");
        engine.Execute("INSERT INTO students (id, year) VALUES (3, 2)");

        var update = engine.Execute("UPDATE students SET name = 'Ria', year = 3 WHERE id = 1 OR id = 2");
        var delete = engine.Execute("DELETE FROM students WHERE name IS NULL");
        var result = engine.Execute("SELECT name, year FROM students WHERE year >= 3 AND name IS NOT NULL ORDER BY id");

        Assert.Equal("2 row(s) updated.", update.Message);
        Assert.Equal("1 row(s) deleted.", delete.Message);
        Assert.Equal(["Ria", "3"], result.Rows[0]);
        Assert.Equal(["Ria", "3"], result.Rows[1]);
    }

    [Fact]
    public void GroupsByColumnsAndFiltersGroupsWithHaving()
    {
        engine.Execute("CREATE DATABASE college");
        engine.Execute("CREATE TABLE enrollments (course TEXT, credits INTEGER)");
        engine.Execute("INSERT INTO enrollments VALUES ('Databases', 4)");
        engine.Execute("INSERT INTO enrollments VALUES ('Databases', 3)");
        engine.Execute("INSERT INTO enrollments VALUES ('Networks', 3)");

        var result = engine.Execute("SELECT course, COUNT(*) AS total, SUM(credits) AS credits FROM enrollments GROUP BY course HAVING COUNT(*) > 1 ORDER BY course");
        var spacedHaving = engine.Execute("SELECT course, COUNT(*) AS total FROM enrollments GROUP BY course HAVING COUNT ( * ) > 1");
        var emptySum = engine.Execute("SELECT SUM(credits) FROM enrollments WHERE credits > 99");

        Assert.Equal(["course", "total", "credits"], result.Columns);
        Assert.Equal(["Databases", "2", "7"], result.Rows[0]);
        Assert.Single(result.Rows);
        Assert.Equal(["Databases", "2"], spacedHaving.Rows[0]);
        Assert.Equal("NULL", emptySum.Rows[0][0]);
    }

    [Fact]
    public void UsesCreatedIndexForEqualityAndSupportsDropCommands()
    {
        engine.Execute("CREATE DATABASE college");
        engine.Execute("CREATE TABLE students (id INTEGER, year INTEGER)");
        engine.Execute("INSERT INTO students VALUES (1, 2)");
        engine.Execute("INSERT INTO students VALUES (2, 3)");
        engine.Execute("CREATE INDEX idx_students_year ON students (year)");

        var indexed = engine.Execute("SELECT id FROM students WHERE year = 2");
        engine.Execute("UPDATE students SET year = 4 WHERE id = 1");
        engine.Execute("DELETE FROM students WHERE id = 2");
        var afterChanges = engine.Execute("SELECT id FROM students WHERE year = 4");

        var reopened = new SqlEngine(dataDirectory);
        reopened.Execute("USE college");
        var afterReload = reopened.Execute("SELECT id FROM students WHERE year = 4");

        engine.Execute("DROP INDEX idx_students_year");
        engine.Execute("DROP TABLE students");

        Assert.Contains("index idx_students_year", indexed.Message);
        Assert.Equal("1", indexed.Rows[0][0]);
        Assert.Contains("index idx_students_year", afterChanges.Message);
        Assert.Equal("1", afterChanges.Rows[0][0]);
        Assert.Contains("index idx_students_year", afterReload.Message);
        Assert.Equal("1", afterReload.Rows[0][0]);
        Assert.Throws<SqlException>(() => engine.Execute("SELECT * FROM students"));
    }

    [Fact]
    public void DropsDatabasesAndSupportsIfExists()
    {
        engine.Execute("CREATE DATABASE college");
        engine.Execute("DROP TABLE IF EXISTS students");
        engine.Execute("DROP DATABASE college");
        engine.Execute("DROP DATABASE IF EXISTS college");

        Assert.Throws<SqlException>(() => engine.Execute("USE college"));
    }

    [Fact]
    public void TransactionsCommitDurablyAndRollbackUncommittedChanges()
    {
        engine.Execute("CREATE DATABASE college");
        engine.Execute("CREATE TABLE students (id INTEGER)");
        engine.Execute("INSERT INTO students VALUES (1)");

        engine.Execute("BEGIN");
        engine.Execute("INSERT INTO students VALUES (2)");
        engine.Execute("COMMIT");

        var secondConnection = new SqlEngine(dataDirectory);
        secondConnection.Execute("USE college");
        Assert.Equal("2", secondConnection.Execute("SELECT COUNT(*) FROM students").Rows[0][0]);

        engine.Execute("BEGIN TRANSACTION");
        engine.Execute("DELETE FROM students WHERE id = 1");
        engine.Execute("ROLLBACK");

        var afterRollback = new SqlEngine(dataDirectory);
        afterRollback.Execute("USE college");
        Assert.Equal(["1", "2"], afterRollback.Execute("SELECT id FROM students ORDER BY id").Rows.Select(row => row[0]));
    }

    public void Dispose()
    {
        if (Directory.Exists(dataDirectory))
        {
            Directory.Delete(dataDirectory, recursive: true);
        }
    }
}
