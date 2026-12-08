using UrsDBEngine.Engine;

namespace UrsDBEngine.UnitTests;

public sealed class SqlEngineTests
{
    [Fact]
    public void SplitStatementsKeepsSemicolonsInsideQuotedStrings()
    {
        var statements = SqlEngine.SplitStatements("CREATE DATABASE notes; INSERT INTO words VALUES ('one; two');");

        Assert.Equal(2, statements.Count);
        Assert.Equal("INSERT INTO words VALUES ('one; two')", statements[1]);
    }

    [Fact]
    public void SplitStatementsRequiresTerminatingSemicolon()
    {
        Assert.Throws<SqlException>(() => SqlEngine.SplitStatements("SELECT * FROM students"));
    }

    [Fact]
    public void SplitStatementsIgnoresLineComments()
    {
        var statements = SqlEngine.SplitStatements("-- setup\nCREATE DATABASE college;\n-- query\nUSE college;");

        Assert.Equal(["CREATE DATABASE college", "USE college"], statements);
    }

    [Fact]
    public void RequiresSelectingDatabaseBeforeTableCommands()
    {
        var engine = new SqlEngine(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N")));

        var error = Assert.Throws<SqlException>(() => engine.Execute("CREATE TABLE students (id INTEGER)"));

        Assert.Contains("No database selected", error.Message);
    }
}
