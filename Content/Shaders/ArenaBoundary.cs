using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ScourgeMod.Content.Shaders;

/// <summary>场地边界的外观。切换风格不会改变判定半径。</summary>
public enum ArenaStyle
{
    Mist,
    Blood,
    Cyber,
    Lightning,
    Runes,
    Ice,
    Spectral,
    Lava,
    Void,
}

/// <summary>Boss 战场的发光圆环。只负责客户端显示，不参与越界、伤害或脱战判定。</summary>
[Autoload(Side = ModSide.Client)]
public sealed class ArenaBoundary : ModSystem
{
    /// <summary>默认每格 2 个世界像素。改为 0 并重新构建可全局恢复平滑版。</summary>
    public const int DefaultPixelSize = 2;

    internal readonly record struct Ring(
        Vector2 Center,
        float Radius,
        Color Color,
        Color CoreColor,
        float Sensitivity,
        float MaxDrift,
        float FadeDistance,
        float WidthScale,
        ArenaStyle Style,
        float Speed,
        int PixelSize
    );

    // 与 ArenaStyle 顺序一致。按名称选取独立的像素着色器，每次只执行选中的风格。
    private static readonly (string Technique, Color Tint)[] Presets =
    {
        ("ArenaBoundary", Color.Cyan),
        (nameof(ArenaStyle.Blood), new Color(238, 20, 52)),
        (nameof(ArenaStyle.Cyber), new Color(0, 222, 255)),
        (nameof(ArenaStyle.Lightning), new Color(93, 132, 255)),
        (nameof(ArenaStyle.Runes), new Color(255, 180, 51)),
        (nameof(ArenaStyle.Ice), new Color(86, 204, 255)),
        (nameof(ArenaStyle.Spectral), new Color(61, 255, 169)),
        (nameof(ArenaStyle.Lava), new Color(255, 80, 8)),
        (nameof(ArenaStyle.Void), new Color(167, 73, 255)),
    };

    private const int Segments = 128;
    private static readonly Vector2[] Directions = CreateDirections();
    private static readonly float OuterCorrection = 1f / MathF.Cos(MathF.PI / Segments);
    private readonly VertexPositionColor[] vertices = new VertexPositionColor[6 * Segments];
    private readonly List<Ring> rings = new();
    private Asset<Effect> effect;
    private long animationTick;

    internal static Color PresetColor(ArenaStyle style) => Presets[(int)style].Tint;

    // 主色透明度在 Shader 中统一应用，自动提亮时只取 RGB，避免重复衰减。
    internal static Color AutoCore(Color tint) =>
        Color.Lerp(new Color(tint.R, tint.G, tint.B), Color.White, 0.75f);

    /// <summary>
    /// 在 Boss 的 AI 中每次更新调用一次，放在客户端提前返回之前。停止调用即隐藏。
    /// 圆周各处根据到本地玩家的距离独立改变粗细、亮度和向外飘动的范围。
    /// </summary>
    /// <param name="center">固定或移动的场地圆心，单位为世界像素。</param>
    /// <param name="radius">核心亮线所在的半径，单位为世界像素。</param>
    /// <param name="color">覆盖预设的主色。默认光雾为青色。A 通道控制整个圆环的强度。</param>
    /// <param name="sensitivity">越大，靠近时越早变粗变亮。1 为标准，0 只保留细线。</param>
    /// <param name="maxDrift">装饰向圆外延伸的最大世界像素数。0 仅保留静态边界。</param>
    /// <param name="fadeDistance">离玩家多远开始增强，单位为世界像素。更远的弧段保留细线。</param>
    /// <param name="widthScale">亮线和光晕的宽度倍率，正值限制在 0.25 到 4 之间。</param>
    /// <param name="coreColor">亮线底色，默认将主色向白色混合 75%。白色分量越高，高光越强。A 通道仅控制亮线强度。</param>
    /// <param name="style">场地预设，默认使用原有的光雾。</param>
    /// <param name="speed">动画速度倍率，范围 0 到 8。0 固定在初始画面，距离响应仍然生效。</param>
    /// <param name="pixelSize">每格的世界像素数。0 或 1 保留平滑效果，最大为 8。</param>
    public static void Show(
        Vector2 center,
        float radius,
        Color? color = null,
        float sensitivity = 1f,
        float maxDrift = 180f,
        float fadeDistance = 600f,
        float widthScale = 1f,
        Color? coreColor = null,
        ArenaStyle style = ArenaStyle.Mist,
        float speed = 1f,
        int pixelSize = DefaultPixelSize
    )
    {
        if (
            Main.dedServ
            || Main.netMode == NetmodeID.Server
            || color?.A == 0
            || (uint)style >= (uint)Presets.Length
            || !float.IsFinite(speed)
            || speed < 0f
            || pixelSize < 0
            || !float.IsFinite(center.X)
            || !float.IsFinite(center.Y)
            || !float.IsFinite(radius)
            || radius <= 0f
            || !float.IsFinite(sensitivity)
            || sensitivity < 0f
            || !float.IsFinite(maxDrift)
            || maxDrift < 0f
            || !float.IsFinite((radius + maxDrift) * OuterCorrection)
            || !float.IsFinite(fadeDistance)
            || fadeDistance <= 0f
            || !float.IsFinite(widthScale)
            || widthScale <= 0f
        )
            return;

        Color tint = color ?? PresetColor(style);
        var ring = new Ring(
            center,
            radius,
            tint,
            coreColor ?? AutoCore(tint),
            sensitivity,
            maxDrift,
            fadeDistance,
            Math.Clamp(widthScale, 0.25f, 4f),
            style,
            Math.Min(speed, 8f),
            pixelSize <= 1 ? 0 : Math.Min(pixelSize, 8)
        );
        List<Ring> active = ModContent.GetInstance<ArenaBoundary>().rings;
        if (!active.Contains(ring))
            active.Add(ring);
    }

    public override void Load()
    {
        effect = ModContent.Request<Effect>(
            "ScourgeMod/Content/Shaders/Effects/ArenaBoundary",
            AssetRequestMode.ImmediateLoad
        );
    }

    public override void PreUpdateEntities()
    {
        // 仅完整世界更新才清空。暂停或同一游戏刻多次绘制时，继续使用最后一帧。
        rings.Clear();
        animationTick++;
    }

    public override void OnWorldUnload()
    {
        rings.Clear();
        animationTick = 0;
    }

    public override void PostDrawTiles()
    {
        if (rings.Count == 0 || Main.gameMenu)
            return;

        GraphicsDevice device = Main.instance.GraphicsDevice;
        Viewport viewport = device.Viewport;
        Matrix view = Main.GameViewMatrix.TransformationMatrix;
        Matrix inverse = Matrix.Invert(view);
        Vector2 half = new(viewport.Width * 0.5f, viewport.Height * 0.5f);
        Vector2 viewCenter = Main.screenPosition + Vector2.Transform(half, inverse);
        float viewRadius = MathF.Max(
            Vector2.TransformNormal(half, inverse).Length(),
            Vector2.TransformNormal(new Vector2(half.X, -half.Y), inverse).Length()
        );
        Matrix projection = Matrix.CreateOrthographicOffCenter(
            0f,
            viewport.Width,
            viewport.Height,
            0f,
            0f,
            1f
        );
        Matrix viewProjection = view * projection;
        Vector2 player = Main.LocalPlayer.Center;

        // 此处原版 SpriteBatch 已结束，直接提交可见弧段，随后还原图形状态。
        BlendState blend = device.BlendState;
        DepthStencilState depth = device.DepthStencilState;
        RasterizerState rasterizer = device.RasterizerState;
        try
        {
            foreach (Ring ring in rings)
            {
                // 先排除完全离屏的圆环，包括镜头位于大圆内部且看不到圆周的情况。
                float padding = MathF.Max(189f * ring.WidthScale, ring.MaxDrift);
                float distance = Vector2.Distance(viewCenter, ring.Center);
                if (MathF.Abs(distance - ring.Radius) > viewRadius + padding)
                    continue;

                Vector2 origin = ring.Center - Main.screenPosition;
                Matrix transform =
                    Matrix.CreateTranslation(origin.X, origin.Y, 0f) * viewProjection;
                Vector2 playerOffset = player - ring.Center;
                int count = BuildVisibleArcs(ring, playerOffset, transform);
                if (count == 0)
                    continue;

                DrawRing(device, ring, playerOffset, transform, count / 3);
            }
        }
        finally
        {
            device.BlendState = blend;
            device.DepthStencilState = depth;
            device.RasterizerState = rasterizer;
        }
    }

    // 面板只绘制一个矩形内的右侧弧段，不切换渲染目标，也不向世界队列提交圆环。
    internal void DrawPreview(
        Rectangle bounds,
        Matrix uiTransform,
        Ring ring,
        float distance,
        float? previewSeconds = null
    )
    {
        if (bounds.Width < 1 || bounds.Height < 1 || ring.Color.A == 0)
            return;

        GraphicsDevice device = Main.instance.GraphicsDevice;
        Viewport viewport = device.Viewport;
        float scale = bounds.Width / 560f;
        float left = ring.Radius - 186f;
        float top = -bounds.Height * 0.5f / scale;
        float right = left + 560f;
        vertices[0] = new VertexPositionColor(new Vector3(left, top, 0f), ring.Color);
        vertices[1] = new VertexPositionColor(new Vector3(right, top, 0f), ring.Color);
        vertices[2] = new VertexPositionColor(new Vector3(left, -top, 0f), ring.Color);
        vertices[3] = vertices[2];
        vertices[4] = vertices[1];
        vertices[5] = new VertexPositionColor(new Vector3(right, -top, 0f), ring.Color);
        Matrix transform =
            Matrix.CreateTranslation(-left, -top, 0f)
            * Matrix.CreateScale(scale, scale, 1f)
            * Matrix.CreateTranslation(bounds.X, bounds.Y, 0f)
            * uiTransform
            * Matrix.CreateOrthographicOffCenter(0f, viewport.Width, viewport.Height, 0f, 0f, 1f);
        BlendState blend = device.BlendState;
        DepthStencilState depth = device.DepthStencilState;
        RasterizerState rasterizer = device.RasterizerState;
        try
        {
            DrawRing(
                device,
                ring,
                new Vector2(ring.Radius - distance, 0f),
                transform,
                2,
                previewSeconds
            );
        }
        finally
        {
            device.BlendState = blend;
            device.DepthStencilState = depth;
            device.RasterizerState = rasterizer;
        }
    }

    private void DrawRing(
        GraphicsDevice device,
        Ring ring,
        Vector2 playerOffset,
        Matrix transform,
        int triangles,
        float? previewSeconds = null
    )
    {
        Effect shader = effect.Value;
        shader.CurrentTechnique = shader.Techniques[Presets[(int)ring.Style].Technique];
        shader.Parameters["uTransform"].SetValue(transform);
        shader.Parameters["uPlayer"].SetValue(playerOffset);
        shader.Parameters["uCoreColor"].SetValue(ring.CoreColor.ToVector4());
        shader
            .Parameters["uResponse"]
            .SetValue(new Vector3(ring.Sensitivity, ring.MaxDrift, ring.PixelSize));
        // 先变速再按 100 秒循环，避免小数倍速在循环处跳帧。
        float time = previewSeconds.HasValue
            ? previewSeconds.Value * ring.Speed % 100f
            : (float)(animationTick * (double)ring.Speed % 6000d) / 60f;
        shader
            .Parameters["uShape"]
            .SetValue(new Vector4(ring.Radius, ring.FadeDistance, ring.WidthScale, time));
        device.BlendState = BlendState.AlphaBlend;
        device.DepthStencilState = DepthStencilState.None;
        device.RasterizerState = RasterizerState.CullNone;
        shader.CurrentTechnique.Passes[0].Apply();
        device.DrawUserPrimitives(PrimitiveType.TriangleList, vertices, 0, triangles);
    }

    private int BuildVisibleArcs(Ring ring, Vector2 playerOffset, Matrix transform)
    {
        // 光晕截断在 3 倍宽度。额外保留一段弧长，确保邻接的两端都覆盖增强区域。
        float reach = ring.FadeDistance + ring.Radius * (MathHelper.TwoPi / Segments);
        float thin = 27f * ring.WidthScale;
        float wide = 189f * ring.WidthScale;
        int count = 0;
        int previousMask = 0;
        Vector2 previousInner = default;
        Vector2 previousOuter = default;
        for (int i = 0; i <= Segments; i++)
        {
            Vector2 dir = Directions[i];
            bool near =
                ring.Sensitivity > 0f
                && Vector2.DistanceSquared(dir * ring.Radius, playerOffset) <= reach * reach;
            float innerPad = near ? wide : thin;
            float outerPad = near ? MathF.Max(wide, ring.MaxDrift) : thin;
            Vector2 inner = dir * MathF.Max(0f, ring.Radius - innerPad);
            // 外弦中点也要覆盖最远的光雾，避免出现多边形裁切边。
            Vector2 outer = dir * ((ring.Radius + outerPad) * OuterCorrection);
            int mask =
                OutsideMask(Vector2.Transform(inner, transform))
                & OutsideMask(Vector2.Transform(outer, transform));
            if (i > 0 && (mask & previousMask) == 0)
            {
                var a = new VertexPositionColor(new Vector3(previousInner, 0f), ring.Color);
                var b = new VertexPositionColor(new Vector3(previousOuter, 0f), ring.Color);
                var c = new VertexPositionColor(new Vector3(inner, 0f), ring.Color);
                var d = new VertexPositionColor(new Vector3(outer, 0f), ring.Color);
                vertices[count++] = a;
                vertices[count++] = b;
                vertices[count++] = c;
                vertices[count++] = c;
                vertices[count++] = b;
                vertices[count++] = d;
            }
            previousInner = inner;
            previousOuter = outer;
            previousMask = mask;
        }
        return count;
    }

    // 正交投影后可见范围为 [-1, 1]。四个角都在屏幕同一侧时，整段无需提交。
    private static int OutsideMask(Vector2 p) =>
        (
            p.X < -1f ? 1
            : p.X > 1f ? 2
            : 0
        )
        | (
            p.Y < -1f ? 4
            : p.Y > 1f ? 8
            : 0
        );

    private static Vector2[] CreateDirections()
    {
        Vector2[] directions = new Vector2[Segments + 1];
        for (int i = 0; i < Segments; i++)
            directions[i] = (MathHelper.TwoPi * i / Segments).ToRotationVector2();
        directions[Segments] = directions[0];
        return directions;
    }
}
