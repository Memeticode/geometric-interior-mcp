using ModelContextProtocol.AspNetCore;
using GeometricInteriorMcp.Rendering;

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddMcpServer()
    .WithHttpTransport(options =>
    {
        options.SessionMode = HttpServerSessionMode.Stateless;  // Do not require persistent MCP session.
    })
    .WithToolsFromAssembly();   // 	Finds tool classes and methods marked with MCP attributes.

builder.Services.AddSingleton<GeometricImageRenderer>();

var app = builder.Build();

app.MapGet("/", () => "Geometric Interior MCP server is running.");
app.MapMcp("/mcp");

app.Run();
