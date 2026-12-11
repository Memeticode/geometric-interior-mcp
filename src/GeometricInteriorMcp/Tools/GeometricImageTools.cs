using System.ComponentModel;
using GeometricInteriorMcp.Models;
using GeometricInteriorMcp.Rendering;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;

namespace GeometricInteriorMcp.Tools;

[McpServerToolType]
public static class GeometricImageTools
{
    [McpServerTool(Name = "generate_random_image")]
    [Description(
        "Generates a random abstract geometric PNG. Optional configuration " +
        "fixes supplied values while unspecified seeds, visual controls, " +
        "and camera settings are randomized.")]
    public static Task<ImageContentBlock> GenerateRandomImage(
        GeometricImageRenderer renderer,
        [Description(
            "Optional fixed settings. Omit for a random 512-by-512 image.")]
        ImageConfiguration? config = null)
    {
        return RenderImageAsync(
            renderer,
            config ?? new ImageConfiguration(),
            randomize: true);
    }

    [McpServerTool(Name = "generate_configured_image")]
    [Description(
        "Generates an abstract geometric PNG using the supplied settings. " +
        "Unspecified settings use defaults, without randomization. " +
        "Choose colors, geometry, light, and flow to express a visual mood.")]
    public static Task<ImageContentBlock> GenerateConfiguredImage(
        GeometricImageRenderer renderer,
        [Description(
            "Image settings. Omitted seeds default to 8, visual controls " +
            "to 0.5, and camera settings to 0.")]
        ImageConfiguration config)
    {
        return RenderImageAsync(renderer, config, randomize: false);
    }

    private static async Task<ImageContentBlock> RenderImageAsync(
        GeometricImageRenderer renderer,
        ImageConfiguration config,
        bool randomize)
    {
        var pngBytes = await renderer.RenderAsync(config, randomize);

        return ImageContentBlock.FromBytes(pngBytes, "image/png");
    }
}