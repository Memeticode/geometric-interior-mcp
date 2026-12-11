using Microsoft.Playwright;

namespace GeometricInteriorMcp.Rendering;

public sealed class GeometricImageRenderer
{
    public async Task<byte[]> RenderAsync()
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

        // These property names match the library's JavaScript config.
        var config = new
        {
            locale = "en",
            aspect = "1:1",
            height = 512,
            seed = new
            {
                arrangement = 4,
                structure = 11,
                detail = 7
            },
            controls = new
            {
                hue = 0.78,
                density = 0.6,
                bloom = 0.7
            }
        };

        var base64 = await page.EvaluateAsync<string>(
            "config => window.renderGeometricImage(config)",
            config);

        return Convert.FromBase64String(base64);
    }
}