using Microsoft.Playwright;
using System.Text.Json;
using System.Text.Json.Serialization;
using GeometricInteriorMcp.Models;

namespace GeometricInteriorMcp.Rendering;

public sealed class GeometricImageRenderer
{
    private static readonly JsonSerializerOptions JsonOptions =
    new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    public async Task<RenderedImage> RenderAsync(
        ImageConfiguration config,
        bool randomize)
    {
        var scriptPath = Path.Combine(
            AppContext.BaseDirectory,
            "Renderer",
            "dist",
            "renderer.js");

        if (!File.Exists(scriptPath))
        {
            throw new FileNotFoundException(
                "Renderer bundle not found. Build the JavaScript bundle, " +
                "then rebuild the .NET project.",
                scriptPath);
        }

        using var playwright = await Playwright.CreateAsync();

        await using var browser = await playwright.Chromium.LaunchAsync(
            new BrowserTypeLaunchOptions
            {
                Headless = true
            });

        var page = await browser.NewPageAsync();

        await page.SetContentAsync(
            "<!doctype html><html><body></body></html>");

        await page.AddScriptTagAsync(new PageAddScriptTagOptions
        {
            Path = scriptPath
        });

        var requestJson = JsonSerializer.Serialize(
            new { config, randomize },
            JsonOptions);

        var result = await page.EvaluateAsync<JsonElement>(
            """
            requestJson => window.renderGeometricImage(JSON.parse(requestJson))
            """,
            requestJson);

        var imageBase64 = result.GetProperty("imageBase64").GetString()
            ?? throw new InvalidOperationException(
                "The renderer returned no image data.");

        return new RenderedImage(
            Convert.FromBase64String(imageBase64),
            result.GetProperty("config").Clone());
    }

}