using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Serialization;
using GeometricInteriorMcp.Models;
using Microsoft.Playwright;

namespace GeometricInteriorMcp.Rendering;

// Registered as a singleton. The gate protects both rendering and browser lifetime.
public sealed class GeometricImageRenderer(ILogger<GeometricImageRenderer> logger)
    : IAsyncDisposable
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    private readonly SemaphoreSlim _gate = new(1, 1);
    private IPlaywright? _playwright;
    private IBrowser? _browser;
    private IPage? _page;
    private bool _disposed;

    public async Task<RenderedImage> RenderAsync(
        ImageConfiguration config,
        bool randomize,
        CancellationToken cancellationToken = default)
    {
        var total = Stopwatch.StartNew();
        // Bound queueing so a busy renderer fails promptly instead of accumulating work.
        if (!await _gate.WaitAsync(TimeSpan.FromSeconds(15), cancellationToken))
        {
            throw new TimeoutException("The image renderer is busy. Please try again shortly.");
        }

        var queueMs = total.ElapsedMilliseconds;
        var stage = "startup";
        try
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            cancellationToken.ThrowIfCancellationRequested();
            var startup = Stopwatch.StartNew();
            await EnsureReadyAsync();
            var startupMs = startup.ElapsedMilliseconds;
            cancellationToken.ThrowIfCancellationRequested();

            var requestJson = JsonSerializer.Serialize(new { config, randomize }, JsonOptions);
            stage = "render";
            var evaluation = Stopwatch.StartNew();
            logger.LogInformation(
                "Image render starting: queue={QueueMs}ms, startup={StartupMs}ms, height={Height}, aspect={Aspect}",
                queueMs, startupMs, config.Height, config.Aspect);

            // EvaluateAsync has no Playwright timeout. WaitAsync bounds this call;
            // on timeout/cancellation the catch below closes Chromium to stop the work.
            var pending = _page!.EvaluateAsync<JsonElement>(
                "requestJson => window.renderGeometricImage(JSON.parse(requestJson))",
                requestJson);
            var result = await pending.WaitAsync(TimeSpan.FromSeconds(60), cancellationToken);
            var evaluationMs = evaluation.ElapsedMilliseconds;

            stage = "decode";
            var decode = Stopwatch.StartNew();
            var imageBase64 = result.GetProperty("imageBase64").GetString()
                ?? throw new InvalidOperationException("The renderer returned no image data.");
            var image = new RenderedImage(
                Convert.FromBase64String(imageBase64),
                result.GetProperty("config").Clone());

            logger.LogInformation(
                "Image render completed: queue={QueueMs}ms, startup={StartupMs}ms, " +
                "evaluation={EvaluationMs}ms, renderAndPng={RenderMs}ms, base64={Base64Ms}ms, " +
                "decode={DecodeMs}ms, total={TotalMs}ms, bytes={Bytes}",
                queueMs, startupMs, evaluationMs,
                result.GetProperty("timings").GetProperty("renderAndPngMs").GetDouble(),
                result.GetProperty("timings").GetProperty("base64Ms").GetDouble(),
                decode.ElapsedMilliseconds, total.ElapsedMilliseconds, image.PngBytes.Length);
            return image;
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception,
                "Image request failed during {Stage} after {ElapsedMs}ms; resetting the browser",
                stage, total.ElapsedMilliseconds);
            // Do not retry a random request silently. The next request gets a clean browser.
            await ResetAsync();
            throw;
        }
        finally
        {
            _gate.Release();
        }
    }

    private async Task EnsureReadyAsync()
    {
        if (_browser is { IsConnected: true } && _page is { IsClosed: false })
        {
            return;
        }

        await ResetAsync();
        var scriptPath = Path.Combine(AppContext.BaseDirectory, "Renderer", "dist", "renderer.js");
        if (!File.Exists(scriptPath))
        {
            throw new FileNotFoundException(
                "Renderer bundle not found. Build the JavaScript bundle, then rebuild the .NET project.",
                scriptPath);
        }

        var clock = Stopwatch.StartNew();
        _playwright = await Playwright.CreateAsync();
        _browser = await _playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions
        {
            Headless = true,
            Timeout = 20_000
        });
        logger.LogInformation("Chromium started in {ElapsedMs}ms", clock.ElapsedMilliseconds);

        clock.Restart();
        _page = await _browser.NewPageAsync();
        _page.SetDefaultTimeout(20_000);
        _page.Crash += (_, _) => logger.LogWarning("Renderer page crashed");
        _page.PageError += (_, error) => logger.LogWarning("Renderer page error: {Error}", error);
        await _page.SetContentAsync("<!doctype html><html><body></body></html>");
        await _page.AddScriptTagAsync(new PageAddScriptTagOptions { Path = scriptPath });
        logger.LogInformation("Renderer page and bundle ready in {ElapsedMs}ms", clock.ElapsedMilliseconds);
    }

    // Called only while holding the gate. Clear fields first, including partially
    // initialized state, so a failed startup cannot poison future requests.
    private async Task ResetAsync()
    {
        var browser = _browser;
        var playwright = _playwright;
        _page = null;
        _browser = null;
        _playwright = null;
        try
        {
            if (browser is not null)
            {
                await browser.CloseAsync().WaitAsync(TimeSpan.FromSeconds(5));
            }
        }
        catch (Exception exception)
        {
            logger.LogDebug(exception, "Browser cleanup failed; disposing the Playwright driver");
        }
        finally
        {
            playwright?.Dispose();
        }
    }

    public async ValueTask DisposeAsync()
    {
        await _gate.WaitAsync();
        try
        {
            if (_disposed) return;
            _disposed = true;
            await ResetAsync();
        }
        finally
        {
            // Leave the gate usable so racing/late callers receive ObjectDisposedException.
            _gate.Release();
        }
    }
}
