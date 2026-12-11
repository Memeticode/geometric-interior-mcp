using System.ComponentModel;
using GeometricInteriorMcp.Rendering;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;

namespace GeometricInteriorMcp.Tools;

[McpServerToolType]
public static class GeometricImageTools
{
    [McpServerTool(Name = "generate_image")]
    [Description("Generates an abstract geometric PNG image.")]
    public static async Task<ImageContentBlock> GenerateImage(
        GeometricImageRenderer renderer)
    {
        var pngBytes = await renderer.RenderAsync();

        return ImageContentBlock.FromBytes(pngBytes, "image/png");
    }
}