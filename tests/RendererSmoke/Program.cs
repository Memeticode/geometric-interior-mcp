using GeometricInteriorMcp.Models;
using GeometricInteriorMcp.Rendering;
using Microsoft.Extensions.Logging;

using var logs = LoggerFactory.Create(builder => builder.AddSimpleConsole());
var bundle = Path.Combine(AppContext.BaseDirectory, "Renderer", "dist", "renderer.js");
Directory.CreateDirectory(Path.GetDirectoryName(bundle)!);
File.Copy(Path.Combine(AppContext.BaseDirectory, "fixture.js"), bundle, overwrite: true);
var renderer = new GeometricImageRenderer(logs.CreateLogger<GeometricImageRenderer>());
await using (renderer)
{
    var config = new ImageConfiguration { Height = 1 };
    var first = await renderer.RenderAsync(config, false);
    var second = await renderer.RenderAsync(config, false);
    Check(first.Config.GetProperty("calls").GetInt32() == 1, "First page call");
    Check(second.Config.GetProperty("calls").GetInt32() == 2, "Warm page reused");

    var concurrent = await Task.WhenAll(
        renderer.RenderAsync(config, false), renderer.RenderAsync(config, false));
    Check(concurrent.Select(image => image.Config.GetProperty("calls").GetInt32())
        .Order().SequenceEqual(new[] { 3, 4 }), "Concurrent requests serialized");

    using (var cancel = new CancellationTokenSource(TimeSpan.FromMilliseconds(200)))
    {
        try
        {
            await renderer.RenderAsync(new ImageConfiguration { Height = 2 }, false, cancel.Token);
            throw new Exception("Expected cancellation");
        }
        catch (OperationCanceledException) { }
    }
    var recovered = await renderer.RenderAsync(config, false);
    Check(recovered.Config.GetProperty("calls").GetInt32() == 1, "Cancellation recreates page");

    try
    {
        await renderer.RenderAsync(new ImageConfiguration { Height = 3 }, false);
        throw new Exception("Expected JavaScript failure");
    }
    catch (Microsoft.Playwright.PlaywrightException) { }
    recovered = await renderer.RenderAsync(config, false);
    Check(recovered.Config.GetProperty("calls").GetInt32() == 1, "Failure recreates page");
}
try
{
    await renderer.RenderAsync(new ImageConfiguration(), false);
    throw new Exception("Expected disposal rejection");
}
catch (ObjectDisposedException) { }
Console.WriteLine("PASS: reuse, serialization, cancellation, recovery, disposal");

// Optional real WebGL test: supply the freshly bundled renderer.js path.
if (args.Length == 1)
{
    File.Copy(Path.GetFullPath(args[0]), bundle, overwrite: true);
    await using var real = new GeometricImageRenderer(logs.CreateLogger<GeometricImageRenderer>());
    var first = await real.RenderAsync(new ImageConfiguration(), false);
    var second = await real.RenderAsync(new ImageConfiguration(), false);
    Check(first.PngBytes.Take(8).SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }), "PNG signature");
    Check(first.PngBytes.SequenceEqual(second.PngBytes), "Configured output reproducible on warm page");
    Console.WriteLine("PASS: two real 512x512 PNGs match; compare timings above");
}

static void Check(bool condition, string description)
{
    if (!condition) throw new Exception(description);
}
