using System.ComponentModel;
using System.Text.Json;
using ModelContextProtocol.Server;
using UrsDBEngine.Engine;

namespace UrsDBEngine.Mcp;

[McpServerToolType]
public sealed class UrsDbTools(SqlEngine engine)
{
    [McpServerTool, Description("Execute one SQL statement using UrsDBEngine. Supports database, table, row, index, SELECT, and transaction commands. It can change or drop data; use only with user approval.")]
    public string ExecuteSql([Description("A single UrsDBEngine SQL statement ending with a semicolon.")] string sql)
    {
        var result = engine.Execute(sql);
        return JsonSerializer.Serialize(new
        {
            result.Message,
            result.Columns,
            result.Rows
        });
    }
}
