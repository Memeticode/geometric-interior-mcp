using System.Text.Json;

namespace GeometricInteriorMcp.Models;

public sealed record RenderedImage(
    byte[] PngBytes,
    JsonElement Config);