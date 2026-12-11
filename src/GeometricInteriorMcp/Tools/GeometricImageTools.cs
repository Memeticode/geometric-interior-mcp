using System.ComponentModel;
using GeometricInteriorMcp.Models;
using GeometricInteriorMcp.Rendering;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using System.Text.Json;

namespace GeometricInteriorMcp.Tools;

[McpServerToolType]
public static class GeometricImageTools
{
    [McpServerTool(Name = "generate_random_image")]
    [Description(
        "Generates a random abstract geometric PNG. Optional configuration " +
        "fixes supplied values while unspecified seeds, visual controls, " +
        "and camera settings are randomized." + 
        " Returns the image and its fully resolved configuration. " +
        "To reproduce or modify an image, pass the returned config to " +
        "generate_configured_image.")]
    public static Task<CallToolResult> GenerateRandomImage(
        GeometricImageRenderer renderer,
        [Description(
            "Optional fixed settings. Omit for a random 512-by-512 image.")]
        ImageConfiguration? config = null,
        CancellationToken cancellationToken = default)
    {
        return RenderImageAsync(
            renderer,
            config ?? new ImageConfiguration(),
            randomize: true,
            cancellationToken);
    }

    [McpServerTool(Name = "generate_configured_image")]
    [Description(
        "Generates an abstract geometric PNG using the supplied settings. " +
        "Unspecified settings use defaults, without randomization. " +
        "Choose colors, geometry, light, and flow to express a visual mood." + 
        " Returns the image and its fully resolved configuration. " +
        "To reproduce or modify an image, pass the returned config to " +
        "generate_configured_image.")]
    public static Task<CallToolResult> GenerateConfiguredImage(
        GeometricImageRenderer renderer,
        [Description(
            "Image settings. Omitted seeds default to 8, visual controls " +
            "to 0.5, and camera settings to 0.")]
        ImageConfiguration config,
        CancellationToken cancellationToken = default)
    {
        return RenderImageAsync(renderer, config, randomize: false, cancellationToken);
    }

    private static async Task<CallToolResult> RenderImageAsync(
        GeometricImageRenderer renderer,
        ImageConfiguration config,
        bool randomize,
        CancellationToken cancellationToken)
    {
        var image = await renderer.RenderAsync(config, randomize, cancellationToken);

        return new CallToolResult
        {
            Content =
            [
                ImageContentBlock.FromBytes(image.PngBytes, "image/png")
            ],
            StructuredContent = JsonSerializer.SerializeToElement(new
            {
                config = image.Config
            })
        };
    }
}