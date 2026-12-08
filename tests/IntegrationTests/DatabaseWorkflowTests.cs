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

    public void Dispose()
    {
        if (Directory.Exists(dataDirectory))
        {
            Directory.Delete(dataDirectory, recursive: true);
        }
    }
}
