using System.ComponentModel;

namespace GeometricInteriorMcp.Models;

public sealed class ImageConfiguration
{
    [Description("Configuration format version. Currently only 1 is supported.")]
    public int? Version { get; init; }

    [Description("Text locale: en, es, fr, it, zh, or ru.")]
    public string? Locale { get; init; }

    [Description(
        "Aspect ratio: 20:13, 16:9, 3:2, 4:3, 1:1, " +
        "3:4, 2:3, 9:16, or 13:20. Defaults to 1:1.")]
    public string Aspect { get; init; } = "1:1";

    [Description(
        "Image height in pixels, 1–4096. Computed width must also " +
        "be at most 4096. Defaults to 512.")]
    public int Height { get; init; } = 512;

    [Description("Scene seeds. Each value is an integer from 0 to 17.")]
    public ImageSeeds? Seed { get; init; }

    [Description("Visual controls. Each value must be between 0 and 1.")]
    public ImageControls? Controls { get; init; }

    [Description("Camera position and orientation.")]
    public ImageCamera? Camera { get; init; }
}

public sealed class ImageSeeds
{
    [Description("Element placement seed, 0–17.")]
    public int? Arrangement { get; init; }

    [Description("Folded-plane structure seed, 0–17.")]
    public int? Structure { get; init; }

    [Description("Color variation and fine-detail seed, 0–17.")]
    public int? Detail { get; init; }
}

public sealed class ImageControls
{
    [Description("Dominant hue around the color wheel, 0–1.")]
    public double? Hue { get; init; }

    [Description("0 = near-monochrome; 1 = full prismatic range.")]
    public double? Spectrum { get; init; }

    [Description("0 = near-grayscale; 1 = vivid colors.")]
    public double? Chroma { get; init; }

    [Description("0 = sparse; 1 = dense.")]
    public double? Density { get; init; }

    [Description("0 = compact and whole; 1 = scattered shards.")]
    public double? Fracture { get; init; }

    [Description("0 = few large forms; 1 = many fine particles.")]
    public double? Scale { get; init; }

    [Description("0 = one lobe; 0.5 = two lobes; 1 = three lobes.")]
    public double? Division { get; init; }

    [Description("0 = broad flat panels; 1 = sharp angular triangles.")]
    public double? Faceting { get; init; }

    [Description("0 = dim; 1 = bright and radiant.")]
    public double? Luminosity { get; init; }

    [Description("0 = tight light pools; 1 = diffuse halos.")]
    public double? Bloom { get; init; }

    [Description("0 = random orientation; 1 = aligned with the flow.")]
    public double? Coherence { get; init; }

    [Description("0 = radial starburst; 0.5 = noise; 1 = orbital bands.")]
    public double? Flow { get; init; }
}

public sealed class ImageCamera
{
    [Description("Zoom from -100 to 100. Zero is the default framing.")]
    public double? Zoom { get; init; }

    [Description("Rotation around the vertical axis, -180 to 180 degrees.")]
    public double? Rotation { get; init; }

    [Description("Elevation above or below the horizon, -90 to 90 degrees.")]
    public double? Elevation { get; init; }
}