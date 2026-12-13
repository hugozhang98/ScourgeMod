using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.ModLoader;

namespace ScourgeMod.Content.Shaders;

public sealed partial class ShaderDemoSystem
{
    private void DrawCanvas(SpriteBatch batch, Layout l, Point mouse)
    {
        string title = ArenaTab
            ? $"{ShaderDemoCommand.StyleName(arena.Style)} / {arena.Style}"
            : $"{Entry.ChineseName} / {Entry.EnglishName}";
        string description = ArenaTab
            ? "右侧圆弧局部预览，模拟玩家从场内靠近边界。"
            : Entry.Description;
        Label(batch, l.At(248, 82, 482, 34), title, Color.White, 0, 1f);
        Label(batch, l.At(248, 118, 482, 28), description, Muted, 0);
        if (ArenaTab)
        {
            // 先提交背景，再直接在面板矩形中绘制两片三角形，不占用世界的圆环队列。
            Fill(batch, l.Preview, day ? new Color(120, 194, 240) : new Color(22, 30, 52));
            batch.End();
            try
            {
                ModContent
                    .GetInstance<ArenaBoundary>()
                    .DrawPreview(
                        l.Preview,
                        Main.UIScaleMatrix,
                        arena.Preview,
                        distance,
                        arena.Seconds
                    );
            }
            finally
            {
                ShaderBatchState.UI.Begin(batch);
            }
            Border(batch, l.Preview, Divider);
            DrawSlider(batch, l, DistanceSlider, mouse);
            Button(batch, l.Background, day ? "背景 / 白天" : "背景 / 夜晚", mouse);
            Button(batch, l.World, "世界预览", mouse, true);
            Label(batch, l.At(248, 520, 310, 28), "世界预览使用玩家的实际位置", Muted, 0);
            return;
        }

        string source = sample switch
        {
            1 => "Hugos",
            2 => "Boss 动画",
            _ => "测试图",
        };
        string bg = background switch
        {
            1 => "白天",
            2 => "夜晚",
            _ => "棋盘格",
        };
        Button(batch, l.Sample, $"样图 / {source}", mouse);
        Button(batch, l.Compare, compare ? "原图对照" : "仅看效果", mouse);
        Button(batch, l.Background, $"背景 / {bg}", mouse);
        Label(batch, l.At(248, 509, 342, 36), $"ShaderPresets.{Entry.EnglishName}", Accent, 0);
        Label(batch, l.At(600, 509, 130, 36), $"t = {Current.Seconds:0.00} s", Muted, 1);

        SampleFrame frame = GetSample();
        ShaderSettings settings = Material;
        Rectangle output = compare ? l.Processed : l.Preview;
        // 原图和效果图采用相同缩放，为实际外扩留出空间，避免阴影和描边超出预览框。
        Vector2 padding = ShaderRenderer.GetPadding(settings);
        float scale = Math.Min(
            output.Width * 0.9f / (frame.Source.Width + 2 * padding.X),
            output.Height * 0.78f / (frame.Source.Height + 2 * padding.Y)
        );
        if (compare)
            DrawSample(batch, l.Original, frame, scale, null);
        DrawSample(batch, output, frame, scale, settings);
    }

    private void DrawSample(
        SpriteBatch batch,
        Rectangle bounds,
        SampleFrame frame,
        float scale,
        ShaderSettings? settings
    )
    {
        if (background == 0)
            DrawChecker(batch, bounds);
        else
            Fill(batch, bounds, background == 1 ? new Color(120, 194, 240) : new Color(22, 30, 52));
        Border(batch, bounds, Divider);
        int heading = bounds.Height / 8;
        Label(
            batch,
            new Rectangle(bounds.X, bounds.Y, bounds.Width, heading),
            settings.HasValue ? "效果" : "原图",
            Color.White
        );
        Vector2 position = new(bounds.Center.X, bounds.Center.Y + heading * 0.5f);
        Vector2 origin = new(frame.Source.Width * 0.5f, frame.Source.Height * 0.5f);
        if (settings.HasValue)
        {
            ShaderRenderer.Draw(
                batch,
                frame.Texture,
                position,
                settings.Value,
                sourceRectangle: frame.Source,
                origin: origin,
                scale: new Vector2(scale),
                restoreState: ShaderBatchState.UI,
                timeSeconds: Current.Seconds
            );
        }
        else
        {
            // Use the same point sampling as ShaderRenderer for a fair comparison.
            batch.End();
            batch.Begin(
                SpriteSortMode.Deferred,
                BlendState.AlphaBlend,
                SamplerState.PointClamp,
                DepthStencilState.None,
                RasterizerState.CullCounterClockwise,
                null,
                Main.UIScaleMatrix
            );
            try
            {
                batch.Draw(
                    frame.Texture,
                    position,
                    frame.Source,
                    Color.White,
                    0f,
                    origin,
                    scale,
                    SpriteEffects.None,
                    0f
                );
            }
            finally
            {
                batch.End();
                ShaderBatchState.UI.Begin(batch);
            }
        }
    }

    private SampleFrame GetSample()
    {
        if (sample == 1)
        {
            itemTexture ??= ModContent.Request<Texture2D>(
                "ScourgeMod/Content/Items/Hugos",
                AssetRequestMode.ImmediateLoad
            );
            return new SampleFrame(itemTexture.Value, itemTexture.Value.Bounds);
        }
        if (sample == 2)
        {
            bossTexture ??= ModContent.Request<Texture2D>(
                "ScourgeMod/Assets/NPC_ViscousFallout",
                AssetRequestMode.ImmediateLoad
            );
            Texture2D texture = bossTexture.Value;
            int count = Math.Max(
                1,
                Main.npcFrameCount[ModContent.NPCType<NPCs.Bosses.ViscousFallout.ViscousFallout>()]
            );
            int height = texture.Height / count;
            int index = (int)(Current.Seconds * 6f) % count;
            return new SampleFrame(
                texture,
                new Rectangle(0, index * height, texture.Width, height)
            );
        }
        testTexture ??= CreateTestTexture();
        return new SampleFrame(testTexture, testTexture.Bounds);
    }

    private static Texture2D CreateTestTexture()
    {
        const int size = 96;
        Color[] pixels = new Color[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x - 48f) / 32f;
                float dy = (y - 49f) / 34f;
                float distance = MathF.Sqrt(dx * dx + dy * dy);
                if (distance >= 1f)
                    continue;
                Color color =
                    x < 42 ? new Color(235, 65, 95)
                    : x > 58 ? new Color(55, 125, 245)
                    : new Color(60, 220, 130);
                color = Color.Lerp(color, Color.White, Math.Clamp((70f - y) / 150f, 0f, 0.35f));
                if (((x / 8 + y / 8) & 1) == 0)
                    color *= 0.78f;
                if (distance > 0.86f)
                    color = new Color(240, 220, 130);
                if ((x >= 31 && x <= 38 || x >= 56 && x <= 63) && y >= 35 && y <= 44)
                    color = new Color(16, 25, 50);
                if (y >= 59 && y <= 64 && x >= 37 && x <= 57)
                    color = Color.White;
                float alpha = Math.Clamp((1f - distance) * 18f, 0f, 1f);
                // Texture2D.SetData expects the same premultiplied alpha convention as sprite assets.
                pixels[x + y * size] = new Color(color.R, color.G, color.B, (byte)255) * alpha;
            }
        }
        Texture2D texture = new(Main.instance.GraphicsDevice, size, size);
        texture.SetData(pixels);
        return texture;
    }

    private static void DrawChecker(SpriteBatch batch, Rectangle bounds)
    {
        const int cell = 18;
        for (int y = bounds.Y; y < bounds.Bottom; y += cell)
        for (int x = bounds.X; x < bounds.Right; x += cell)
            Fill(
                batch,
                new Rectangle(
                    x,
                    y,
                    Math.Min(cell, bounds.Right - x),
                    Math.Min(cell, bounds.Bottom - y)
                ),
                ((x - bounds.X) / cell + (y - bounds.Y) / cell) % 2 == 0
                    ? new Color(31, 39, 51)
                    : new Color(43, 52, 65)
            );
    }

    private readonly record struct SampleFrame(Texture2D Texture, Rectangle Source);
}
