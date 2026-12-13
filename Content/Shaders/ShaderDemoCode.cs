using System;
using System.Collections.Generic;
using System.Globalization;
using Microsoft.Xna.Framework;

namespace ScourgeMod.Content.Shaders;

/// <summary>按当前帧的实际参数生成可粘贴的 C#，保留游戏代码中的场地圆心和判定半径。</summary>
internal static class ShaderDemoCode
{
    internal static string Sprite(ShaderSettings settings)
    {
        Vector4 p = settings.Parameters0;
        Vector4 q = settings.Parameters1;
        string x = Number(p.X),
            y = Number(p.Y),
            z = Number(p.Z),
            w = Number(p.W);
        string color = Tint(new Color(settings.Color0));
        string args = settings.Kind switch
        {
            ShaderEffectKind.HueShift =>
                $"hueDegrees: {Degrees(p.X)}, saturation: {Number(p.Y + 1f)}, brightness: {Number(p.Z + 1f)}",
            ShaderEffectKind.ColorSwap =>
                $"red: {color}, green: {Tint(new Color(settings.Color1))}, blue: {Tint(new Color(settings.Color2))}, "
                    + $"blend: {w}, redLuminosity: {x}, greenLuminosity: {y}, blueLuminosity: {z}",
            ShaderEffectKind.Gradient =>
                $"topLeft: {color}, topRight: {Tint(new Color(settings.Color1))}, "
                    + $"bottomLeft: {Tint(new Color(settings.Color2))}, bottomRight: {Tint(new Color(settings.Color3))}, "
                    + $"blend: {x}, horizontalPower: {y}, verticalPower: {z}",
            ShaderEffectKind.Fade =>
                $"amount: {x}, edgeColor: {color}, burnWidth: {y}, noiseScale: {z}",
            ShaderEffectKind.Outline =>
                $"color: {color}, width: {x}, opacity: {y}, distortion: {z}, noiseScale: {w}, noiseSpeed: {Pair(q.X, q.Y)}",
            ShaderEffectKind.InnerOutline =>
                $"color: {color}, thickness: {x}, opacity: {y}, glow: {z}",
            ShaderEffectKind.Glow =>
                $"color: {color}, intensity: {x}, distortion: {y}, noiseScale: {z}, noiseSpeed: {Pair(q.X, q.Y)}",
            ShaderEffectKind.Shine =>
                $"position: {x}, color: {color}, width: {z}, angleDegrees: {Degrees(p.Y)}, intensity: {w}",
            ShaderEffectKind.Shadow => $"offset: {Pair(p.X, p.Y)}, color: {color}, opacity: {z}",
            ShaderEffectKind.Ghost => $"colorBoost: {x}, transparency: {y}, blend: {z}",
            ShaderEffectKind.Hologram =>
                $"color: {color}, spacing: {x}, speed: {y}, minAlpha: {z}, maxAlpha: {w}, blend: {Number(q.X)}",
            ShaderEffectKind.Glitch => $"displacement: {x}, blockSize: {y}, speed: {z}",
            ShaderEffectKind.Pixel => $"blockSize: {x}, alphaCutoff: {y}",
            ShaderEffectKind.Blur => $"radius: {x}",
            ShaderEffectKind.TikTok => $"offset: {x}, fringeAlpha: {y}",
            ShaderEffectKind.Scroll => $"speed: {Pair(p.X, p.Y)}, offset: {Pair(p.Z, p.W)}",
            ShaderEffectKind.Shake =>
                $"amplitude: {Pair(p.X, p.Y)}, frequency: {z}, phaseDegrees: {Degrees(p.W)}",
            ShaderEffectKind.Distortion =>
                $"strength: {x}, noiseScale: {y}, noiseSpeed: {Pair(q.X, q.Y)}",
            ShaderEffectKind.Fill => $"left: {x}, right: {y}, top: {z}, bottom: {w}",
            ShaderEffectKind.Zoom => $"zoom: {x}, center: {Pair(p.Y, p.Z)}",
            ShaderEffectKind.Twist =>
                $"angleDegrees: {Degrees(p.X)}, radius: {y}, center: {Pair(p.Z, p.W)}",
            ShaderEffectKind.Pinch or ShaderEffectKind.FishEye =>
                $"amount: {x}, center: {Pair(p.Y, p.Z)}",
            ShaderEffectKind.Wave =>
                $"strength: {x}, wavelength: {y}, speed: {z}, center: {Pair(q.X, q.Y)}",
            ShaderEffectKind.HandDrawn => $"strength: {x}, frequency: {y}, framesPerSecond: {z}",
            _ => throw new ArgumentOutOfRangeException(nameof(settings)),
        };
        return $"ShaderPresets.{settings.Kind}({args})";
    }

    internal static string Arena(ArenaBoundary.Ring ring, bool usePresetColor, bool useAutoCore)
    {
        var args = new List<string> { "SceneCenter", "ExitDistance" };
        if (!usePresetColor)
            args.Add($"color: {Tint(ring.Color)}");
        if (ring.Sensitivity != 1f)
            args.Add($"sensitivity: {Number(ring.Sensitivity)}");
        if (ring.MaxDrift != 180f)
            args.Add($"maxDrift: {Number(ring.MaxDrift)}");
        if (ring.FadeDistance != 600f)
            args.Add($"fadeDistance: {Number(ring.FadeDistance)}");
        if (ring.WidthScale != 1f)
            args.Add($"widthScale: {Number(ring.WidthScale)}");
        if (!useAutoCore)
            args.Add($"coreColor: {Tint(ring.CoreColor)}");
        if (ring.Style != ArenaStyle.Mist)
            args.Add($"style: ArenaStyle.{ring.Style}");
        if (ring.Speed != 1f)
            args.Add($"speed: {Number(ring.Speed)}");
        if (ring.PixelSize != ArenaBoundary.DefaultPixelSize)
            args.Add($"pixelSize: {ring.PixelSize}");
        return $"ArenaBoundary.Show({string.Join(", ", args)});";
    }

    private static string Number(float value) =>
        value.ToString("0.######", CultureInfo.InvariantCulture) + "f";

    private static string Degrees(float radians) => Number(MathHelper.ToDegrees(radians));

    private static string Pair(float x, float y) => $"new Vector2({Number(x)}, {Number(y)})";

    private static string Tint(Color color) =>
        color.A == 255
            ? $"new Color({color.R}, {color.G}, {color.B})"
            : $"new Color({color.R}, {color.G}, {color.B}, {color.A})";
}
