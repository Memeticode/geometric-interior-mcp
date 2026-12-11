using System.ComponentModel;
using ModelContextProtocol.Server;

namespace GeometricInteriorMcp.Tools;

// The central MCP concept. You write an ordinary c# method, and the SDK exposes it as a discoverable tool.

[McpServerToolType]
public static class DiagnosticTools
{
    [McpServerTool(Name = "echo")]
    [Description("Returns the supplied message to verify that the MCP connection works.")]
    public static string Echo(
        [Description("The message to return.")] string message)
    {
        return message;
    }
} 