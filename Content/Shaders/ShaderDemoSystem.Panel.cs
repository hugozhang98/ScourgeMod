using System;
using System.Globalization;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.GameInput;

namespace ScourgeMod.Content.Shaders;

public sealed partial class ShaderDemoSystem
{
    private static readonly Color Accent = new(104, 232, 241);
    private static readonly Color Muted = new(168, 192, 218);
    private static readonly Color Divider = new(57, 78, 105);
    private static readonly Color[] Palette =
    [
        Color.White,
        new(255, 54, 80),
        Color.Orange,
        Color.Gold,
        new(92, 250, 122),
        Color.Cyan,
        new(68, 128, 255),
        new(161, 85, 255),
        Color.HotPink,
        Color.Black,
    ];
    private static readonly DemoSlider[] Channels =
    [
        new("红 R", 0, 255, 0, 1),
        new("绿 G", 0, 255, 0, 1),
        new("蓝 B", 0, 255, 0, 1),
        new("不透明度 A", 0, 255, 255, 1),
    ];
    private static readonly Color[] ChannelColors =
    [
        new(255, 94, 112),
        new(86, 225, 148),
        new(99, 158, 255),
        Color.LightGray,
    ];

    // 更新和绘制共用相同的 UI 坐标。绘制层内的 Main.screenWidth 已经除过 UI 缩放。
    private static Vector2 Screen =>
        PlayerInput.OriginalScreenSize / Math.Max(0.1f, Main.UIScaleMatrix.M11);

    private static Layout GetLayout()
    {
        Vector2 screen = Screen;
        float scale = Math.Clamp(
            Math.Min((screen.X - 20) / 1080f, (screen.Y - 20) / 610f),
            0.1f,
            1f
        );
        return new Layout(
            (int)((screen.X - 1080 * scale) / 2),
            (int)((screen.Y - 610 * scale) / 2),
            scale
        );
    }

    private static ArenaToolbar GetArenaToolbar()
    {
        Vector2 screen = Screen;
        float scale = Math.Clamp((screen.X - 16) / 510f, 0.1f, 1f);
        return new ArenaToolbar(
            new Layout((int)((screen.X - 510 * scale) / 2), (int)(screen.Y - 80 * scale), scale)
        );
    }

    private readonly record struct ArenaToolbar(Layout Bar)
    {
        public Rectangle Panel => Bar.At(0, 0, 510, 44);
        public Rectangle Previous => Bar.At(6, 6, 32, 32);
        public Rectangle Next => Bar.At(182, 6, 32, 32);
        public Rectangle PixelSize => Bar.At(220, 6, 62, 32);
        public Rectangle Edit => Bar.At(288, 6, 74, 32);
        public Rectangle Sprites => Bar.At(368, 6, 98, 32);
        public Rectangle Close => Bar.At(472, 6, 32, 32);
    }

    private readonly record struct Layout(int X, int Y, float Scale)
    {
        public const int Rows = 13;

        private int Unit(int n) => (int)MathF.Round(n * Scale);

        public Rectangle At(int x, int y, int width, int height) =>
            new(
                X + Unit(x),
                Y + Unit(y),
                Math.Max(1, Unit(x + width) - Unit(x)),
                Math.Max(1, Unit(y + height) - Unit(y))
            );

        public Rectangle Panel => At(0, 0, 1080, 610);
        public Rectangle Basic => At(208, 14, 158, 38);
        public Rectangle Arena => At(372, 14, 158, 38);
        public Rectangle Pause => At(686, 14, 76, 38);
        public Rectangle Reset => At(770, 14, 92, 38);
        public Rectangle Copy => At(870, 14, 134, 38);
        public Rectangle Close => At(1022, 14, 38, 38);
        public Rectangle Sidebar => At(18, 88, 206, Rows * 32);

        public Rectangle Row(int n) => At(18, 88 + n * 32, 206, 30);

        public Rectangle PreviousPage => At(18, 516, 44, 32);
        public Rectangle NextPage => At(180, 516, 44, 32);
        public Rectangle Preview => At(248, 156, 482, 286);
        public Rectangle Original => At(248, 156, 237, 286);
        public Rectangle Processed => At(493, 156, 237, 286);
        public Rectangle Sample => At(248, 460, 176, 36);
        public Rectangle Compare => At(432, 460, 140, 36);
        public Rectangle Background => At(580, 460, 150, 36);
        public Rectangle World => At(580, 508, 150, 40);
        public Rectangle Parameters => At(764, 88, 144, 36);
        public Rectangle Colors => At(916, 88, 144, 36);

        public Rectangle ColorSlot(int i, int count) =>
            At(764 + i * (300 / count), 138, 300 / count - 4, 36);

        public Rectangle Swatch(int i) => At(766 + i * 30, 240, 24, 24);

        public Rectangle RestoreColor => At(938, 188, 122, 34);

        public Rectangle Slider(int index, bool color) =>
            index == DistanceSlider
                ? At(248, 460, 310, 64)
                : At(764, (color ? 278 : 138) + index * (color ? 58 : 57), 296, 52);

        public Rectangle Track(int index, bool color)
        {
            Rectangle row = Slider(index, color);
            int pad = Unit(7);
            return new Rectangle(
                row.X + pad,
                row.Y + Unit(34),
                Math.Max(1, row.Width - pad * 2),
                Math.Max(1, Unit(6))
            );
        }
    }

    private bool DrawInterface()
    {
        if (view == View.Closed || Main.gameMenu)
            return true;
        SpriteBatch batch = Main.spriteBatch;
        Point mouse = GetMouse().ToPoint();
        if (MouseArea.Contains(mouse) || drag.HasValue)
            BlockMouseInput();
        if (view == View.World)
        {
            ArenaToolbar bar = GetArenaToolbar();
            Fill(batch, bar.Panel, new Color(16, 23, 38, 238));
            Border(batch, bar.Panel, Divider);
            Button(batch, bar.Previous, "<", mouse);
            Label(
                batch,
                bar.Bar.At(42, 6, 136, 32),
                ShaderDemoCommand.DescribeStyle(arena.Style),
                Accent
            );
            Button(batch, bar.Next, ">", mouse);
            Button(batch, bar.PixelSize, PixelLabel(), mouse);
            Button(batch, bar.Edit, "调参数", mouse);
            Button(batch, bar.Sprites, "基础面板", mouse);
            Button(batch, bar.Close, "X", mouse);
            return true;
        }

        Layout l = GetLayout();
        Fill(batch, l.Panel, new Color(15, 23, 39, 252));
        Fill(batch, l.At(0, 0, 1080, 66), new Color(24, 37, 59));
        Fill(batch, l.At(0, 66, 1080, 1), Divider);
        Fill(batch, l.At(236, 86, 1, 462), Divider);
        Fill(batch, l.At(746, 86, 1, 462), Divider);
        Fill(batch, l.At(18, 566, 1042, 1), Divider);
        Border(batch, l.Panel, new Color(87, 124, 156));
        Fill(batch, l.At(20, 20, 5, 26), Accent);
        Label(batch, l.At(38, 13, 158, 40), "Shader Demo", Color.White, 0, 1.05f);
        Button(batch, l.Basic, $"基础 Shader  {basics.Length}", mouse, !ArenaTab);
        Button(batch, l.Arena, $"场地 Shader  {ArenaStyles.Length}", mouse, ArenaTab);
        Button(batch, l.Pause, Current.Paused ? "继续" : "暂停", mouse, Current.Paused);
        Button(batch, l.Reset, "重置参数", mouse);
        Button(
            batch,
            l.Copy,
            copyNotice > 0 ? (copyFailed ? "复制失败" : "已复制") : "复制代码",
            mouse
        );
        Button(batch, l.Close, "X", mouse);
        DrawList(batch, l, mouse);
        DrawCanvas(batch, l, mouse);
        DrawInspector(batch, l, mouse);

        string tip = l.Copy.Contains(mouse)
            ? (
                ArenaTab
                    ? "复制外观调用，保留 SceneCenter 和 ExitDistance"
                    : "复制当前帧的 ShaderPresets 表达式"
            )
            : "滚轮切换列表或微调数值    拖动滑条实时预览    Esc 关闭";
        Label(batch, l.At(18, 574, 730, 26), tip, Muted, 0);
        Label(batch, l.At(762, 574, 298, 26), "仅预览，不修改游戏逻辑", Muted, 1);
        return true;
    }

    private void DrawList(SpriteBatch batch, Layout l, Point mouse)
    {
        int start = ArenaTab ? 0 : page * Layout.Rows;
        int count = ArenaTab ? ArenaStyles.Length : basics.Length;
        for (int i = 0; i < Layout.Rows && start + i < count; i++)
        {
            int index = start + i;
            Rectangle row = l.Row(i);
            bool active = index == (ArenaTab ? (int)arena.Style : selected);
            bool hover = row.Contains(mouse);
            if (active || hover)
                Fill(batch, row, active ? new Color(33, 75, 99) : new Color(34, 50, 72));
            if (active)
                Fill(batch, l.At(18, 88 + i * 32, 3, 30), Accent);
            string name;
            if (ArenaTab)
            {
                ArenaStyle style = ArenaStyles[index];
                Fill(batch, l.At(33, 97 + i * 32, 12, 12), ArenaBoundary.PresetColor(style));
                name = $"{ShaderDemoCommand.StyleName(style)}   {style}";
            }
            else
            {
                Label(batch, l.At(24, 88 + i * 32, 32, 30), $"{index + 1:00}", Muted);
                name = ShaderDemoCatalog.Entries[index].ChineseName;
            }
            Label(batch, l.At(62, 88 + i * 32, 155, 30), name, active ? Accent : Color.White, 0);
        }
        if (ArenaTab)
        {
            Label(batch, l.At(22, 400, 198, 30), "Boss 场地边界", Accent, 0);
            Label(batch, l.At(22, 436, 198, 26), "切换风格保留手调颜色", Muted, 0);
            Label(batch, l.At(22, 466, 198, 26), "可在调色页恢复预设", Muted, 0);
            return;
        }

        int pages = (basics.Length + Layout.Rows - 1) / Layout.Rows;
        Button(batch, l.PreviousPage, "<", mouse);
        Label(batch, l.At(66, 516, 110, 32), $"{page + 1} / {pages}", Muted);
        Button(batch, l.NextPage, ">", mouse);
    }

    private void DrawInspector(SpriteBatch batch, Layout l, Point mouse)
    {
        bool color = editingColor >= 0;
        Button(batch, l.Parameters, "参数", mouse, !color);
        int slots = Current.Colors.Length;
        if (slots > 0)
        {
            Button(batch, l.Colors, "调色", mouse, color);
            Color tint = Current.GetColor(Math.Max(0, editingColor));
            Fill(batch, l.At(930, 100, 12, 12), new Color(tint.R, tint.G, tint.B));
        }
        else
            Label(batch, l.Colors, "无颜色参数", Muted);

        if (color)
        {
            for (int i = 0; i < slots; i++)
            {
                Rectangle box = l.ColorSlot(i, slots);
                Button(batch, box, Current.Colors[i].Label, mouse, i == editingColor);
                Color c = Current.GetColor(i);
                Fill(
                    batch,
                    l.At(768 + i * (300 / slots), 169, 300 / slots - 12, 3),
                    new Color(c.R, c.G, c.B)
                );
            }
            Color value = Current.GetColor(editingColor);
            string hex = $"#{value.R:X2}{value.G:X2}{value.B:X2}";
            if (Current.Colors[editingColor].HasAlpha)
                hex += $"{value.A:X2}";
            DrawChecker(batch, l.At(764, 188, 34, 34));
            Fill(batch, l.At(764, 188, 34, 34), Color.FromNonPremultiplied(value.ToVector4()));
            Label(batch, l.At(805, 188, 127, 34), hex, Color.White, 0);
            string restore =
                !ArenaTab ? "恢复此颜色"
                : editingColor == 0 ? "跟随预设"
                : "自动提亮";
            bool auto =
                ArenaTab
                && (
                    editingColor == 0 ? !arena.MainOverride.HasValue : !arena.CoreOverride.HasValue
                );
            Button(batch, l.RestoreColor, restore, mouse, auto);
            for (int i = 0; i < Palette.Length; i++)
            {
                Rectangle swatch = l.Swatch(i);
                Fill(batch, swatch, Palette[i]);
                Border(batch, swatch, swatch.Contains(mouse) ? Color.White : Divider);
            }
            string note =
                !ArenaTab ? "选择色块或逐通道调节"
                : editingColor == 0 ? "主色 A 控制整条边界"
                : "线芯 A 只控制核心亮线";
            Label(batch, l.At(764, 518, 296, 28), note, Muted, 0);
        }
        for (int i = 0; i < SliderCount; i++)
            DrawSlider(batch, l, i, mouse);
    }

    private string PixelLabel() => arena.PixelSize == 0 ? "平滑" : $"{arena.PixelSize} px";

    private void DrawSlider(SpriteBatch batch, Layout l, int index, Point mouse)
    {
        bool color = editingColor >= 0 && index != DistanceSlider;
        Rectangle row = l.Slider(index, color);
        Rectangle track = l.Track(index, color);
        DemoSlider s = SliderAt(index);
        float value = ValueAt(index);
        float fraction = (value - s.Minimum) / (s.Maximum - s.Minimum);
        string text =
            ArenaTab && !color && index == ArenaDemoValues.PixelIndex
                ? PixelLabel()
                : value.ToString("0.##", CultureInfo.InvariantCulture);
        Color tint = color ? ChannelColors[index] : Accent;
        bool active = row.Contains(mouse) || drag == index;
        Rectangle label = new(row.X, row.Y, (int)(row.Width * 0.73f), (int)(row.Height * 0.5f));
        Label(batch, label, s.Label, active ? Color.White : Muted, 0);
        label.X = label.Right;
        label.Width = row.Right - label.X;
        Label(batch, label, text, tint, 1);
        Fill(batch, track, new Color(58, 76, 101));
        track.Width = (int)MathF.Round(track.Width * fraction);
        if (track.Width > 0)
            Fill(batch, track, tint);
        int size = Math.Max(2, (int)(5 * l.Scale));
        Fill(
            batch,
            new Rectangle(track.Right - size, track.Y - size, size * 2, track.Height + 2 * size),
            active ? Color.White : Color.Lerp(tint, Color.White, 0.62f)
        );
    }

    private static void Button(
        SpriteBatch batch,
        Rectangle box,
        string text,
        Point mouse,
        bool active = false
    )
    {
        bool hover = box.Contains(mouse);
        Fill(
            batch,
            box,
            active ? new Color(32, 83, 106)
                : hover ? new Color(51, 74, 100)
                : new Color(34, 51, 76)
        );
        Border(
            batch,
            box,
            active ? Accent
                : hover ? Muted
                : Divider
        );
        Label(batch, box, text, active ? Accent : Color.White);
    }

    private static void Label(
        SpriteBatch batch,
        Rectangle box,
        string text,
        Color color,
        float align = 0.5f,
        float maxScale = 0.85f
    )
    {
        Vector2 size = FontAssets.MouseText.Value.MeasureString(text);
        float scale = Math.Min(
            maxScale,
            Math.Min(
                (box.Width - 4) / Math.Max(1f, size.X),
                (box.Height - 2) / Math.Max(1f, size.Y)
            )
        );
        if (scale <= 0f)
            return;
        Vector2 position = new(
            box.X + 2 + (box.Width - 4 - size.X * scale) * align,
            box.Y + (box.Height - size.Y * scale) * 0.5f
        );
        Utils.DrawBorderString(batch, text, position, color, scale);
    }

    private static void Fill(SpriteBatch batch, Rectangle bounds, Color color) =>
        batch.Draw(TextureAssets.MagicPixel.Value, bounds, color);

    private static void Border(SpriteBatch batch, Rectangle bounds, Color color)
    {
        Fill(batch, new Rectangle(bounds.X, bounds.Y, bounds.Width, 1), color);
        Fill(batch, new Rectangle(bounds.X, bounds.Bottom - 1, bounds.Width, 1), color);
        Fill(batch, new Rectangle(bounds.X, bounds.Y, 1, bounds.Height), color);
        Fill(batch, new Rectangle(bounds.Right - 1, bounds.Y, 1, bounds.Height), color);
    }
}
