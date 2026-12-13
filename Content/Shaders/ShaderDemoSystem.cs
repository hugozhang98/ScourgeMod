using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using ReLogic.Content;
using ReLogic.OS;
using Terraria;
using Terraria.GameInput;
using Terraria.ModLoader;
using Terraria.UI;

namespace ScourgeMod.Content.Shaders;

/// <summary>客户端调试面板。编辑器和世界预览互斥，关闭后只保留内存中的参数。</summary>
public sealed partial class ShaderDemoSystem : ModSystem
{
    private enum View
    {
        Closed,
        Basic,
        Arena,
        World,
    }

    private static readonly ArenaStyle[] ArenaStyles = Enum.GetValues<ArenaStyle>();
    private readonly ShaderDemoInputCapture input = new();
    private readonly ShaderDemoValues[] basics = Array.ConvertAll(
        ShaderDemoCatalog.Entries,
        entry => new ShaderDemoValues(entry.Sliders, entry.Colors)
    );
    private readonly ArenaDemoValues arena = new();
    private Vector2? rightEdge;
    private View view;
    private int selected;
    private int page;
    private int sample;
    private int background;
    private bool day;
    private bool compare = true;
    private bool wasEscapeDown;
    private bool inventoryLastFrame;
    private int editingColor = -1;
    private int? drag;
    private float distance = 120f;
    private float copyNotice;
    private bool copyFailed;
    private Texture2D testTexture;
    private Asset<Texture2D> itemTexture;
    private Asset<Texture2D> bossTexture;

    public bool Visible => view is View.Basic or View.Arena;
    internal ArenaStyle ArenaPreviewStyle => arena.Style;
    internal bool BlocksGameplayMouse => input.BlocksMouse;
    private bool ArenaTab => view == View.Arena;
    private ShaderDemoEntry Entry => ShaderDemoCatalog.Entries[selected];
    private ShaderDemoValues Current => ArenaTab ? arena : basics[selected];
    private ShaderSettings Material => Entry.Create(Current.Values, Current.Tints, Current.Seconds);

    public void SetVisible(bool visible) => SwitchTo(visible ? View.Basic : View.Closed);

    internal void OpenArenaPanel() => SwitchTo(View.Arena);

    private void SwitchTo(View next)
    {
        if (Main.dedServ || view == next)
            return;
        if (view == View.Closed)
        {
            inventoryLastFrame = Main.playerInventory;
            input.CaptureHeldButtons(
                Main.mouseLeft || input.LeftDown,
                Main.mouseRight || input.RightDown
            );
        }
        if (next is View.Basic or View.Closed)
            rightEdge = null;
        view = next;
        editingColor = -1;
        drag = null;
        copyNotice = 0f;
    }

    internal bool ToggleArena()
    {
        if (view == View.World)
        {
            SetVisible(false);
            return false;
        }
        ShowArena(arena.Style);
        return true;
    }

    internal void ShowArena(ArenaStyle style)
    {
        SwitchTo(View.World);
        // 固定右侧圆周。调半径后返回世界时，观察位置仍在同一段边界上。
        rightEdge ??= Main.LocalPlayer.Center + new Vector2(120f, 0f);
        arena.Style = style;
    }

    internal void CycleArena(bool forward)
    {
        int count = ArenaStyles.Length;
        int next = ((int)arena.Style + (forward ? 1 : -1) + count) % count;
        ShowArena(ArenaStyles[next]);
    }

    public override void PostUpdateEverything()
    {
        if (view == View.World && rightEdge is Vector2 edge)
            arena.Show(edge);
    }

    private Rectangle MouseArea => Visible ? GetLayout().Panel : GetArenaToolbar().Panel;

    public override void PostUpdateInput()
    {
        if (Main.dedServ)
            return;
        if (Main.gameMenu)
        {
            input.Reset();
            drag = null;
            return;
        }

        bool open = view != View.Closed;
        Point mouse = open ? GetMouse().ToPoint() : default;
        bool inside = open && MouseArea.Contains(mouse);
        // Read physical edges before masking them for inventory, world and other UI layers.
        input.Update(open, inside, Main.mouseLeft, Main.mouseRight);
        int wheel = Math.Sign(PlayerInput.ScrollWheelDeltaForUI);
        if (Visible)
            UpdatePanel(GetLayout(), mouse, inside, wheel);
        else if (view == View.World && inside)
        {
            if (input.LeftPressed)
                HandleArenaClick(GetArenaToolbar(), mouse);
            else if (wheel != 0)
                CycleArena(wheel < 0);
        }

        if (input.BlocksMouse)
        {
            BlockMouseInput();
            PlayerInput.LockVanillaMouseScroll("ScourgeMod:ShaderDemo");
        }
    }

    public override void UpdateUI(GameTime gameTime)
    {
        bool escapeDown = Keyboard.GetState().IsKeyDown(Keys.Escape);
        if (view != View.Closed && !Main.gameMenu)
        {
            if (escapeDown && !wasEscapeDown && !Main.drawingPlayerChat)
            {
                SetVisible(false);
                Main.playerInventory = inventoryLastFrame;
            }
            else
            {
                if (Visible)
                {
                    float elapsed = Math.Clamp(
                        (float)gameTime.ElapsedGameTime.TotalSeconds,
                        0f,
                        0.1f
                    );
                    Current.Advance(elapsed, !ArenaTab && Entry.AutoFade);
                    copyNotice = Math.Max(0f, copyNotice - elapsed);
                }
                inventoryLastFrame = Main.playerInventory;
            }
        }
        wasEscapeDown = escapeDown;
    }

    public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers)
    {
        if (Main.dedServ)
            return;
        // Inventory and shop layers read the global buttons directly, before our
        // visual layer. Reapply the mask before any of those layers can see them.
        layers.Insert(
            0,
            new LegacyGameInterfaceLayer(
                "ScourgeMod: Shader Demo Input",
                GuardInterfaceInput,
                InterfaceScaleType.UI
            )
        );
        int index = layers.FindIndex(layer => layer.Name == "Vanilla: Mouse Text");
        if (index < 0)
            index = layers.Count;
        layers.Insert(
            index,
            new LegacyGameInterfaceLayer(
                "ScourgeMod: Shader Demo",
                DrawInterface,
                InterfaceScaleType.UI
            )
        );
    }

    public override void Unload()
    {
        OnWorldUnload();
        itemTexture = null;
        bossTexture = null;
        Texture2D previous = testTexture;
        testTexture = null;
        if (previous != null)
            Main.QueueMainThreadAction(previous.Dispose);
    }

    public override void OnWorldUnload()
    {
        SetVisible(false);
        input.Reset();
    }

    private bool GuardInterfaceInput()
    {
        if (
            !Main.gameMenu
            && (
                input.BlocksMouse
                || (view != View.Closed && MouseArea.Contains(GetMouse().ToPoint()))
            )
        )
            BlockMouseInput();
        return true;
    }

    private void HandleArenaClick(ArenaToolbar toolbar, Point point)
    {
        if (toolbar.Previous.Contains(point))
            CycleArena(false);
        else if (toolbar.Next.Contains(point))
            CycleArena(true);
        else if (toolbar.Edit.Contains(point))
            OpenArenaPanel();
        else if (toolbar.PixelSize.Contains(point))
            arena.PixelSize = arena.PixelSize switch
            {
                2 => 3,
                3 => 4,
                4 => 0,
                _ => 2,
            };
        else if (toolbar.Sprites.Contains(point))
            SetVisible(true);
        else if (toolbar.Close.Contains(point))
            SetVisible(false);
    }

    private void Select(int index)
    {
        if (ArenaTab)
        {
            arena.Style = ArenaStyles[index];
            return;
        }
        selected = index;
        page = index / Layout.Rows;
        editingColor = -1;
    }

    private void UpdatePanel(Layout layout, Point mouse, bool inside, int wheel)
    {
        if (!input.LeftDown)
            drag = null;
        if (drag is int held)
        {
            Adjust(layout, held, mouse.X, 0);
            return;
        }
        if (!inside || (!input.LeftPressed && wheel == 0))
            return;

        if (layout.Sidebar.Contains(mouse))
        {
            int count = ArenaTab ? ArenaStyles.Length : basics.Length;
            if (wheel != 0)
            {
                int index = ArenaTab ? (int)arena.Style : selected;
                Select((index - wheel + count) % count);
                return;
            }
            for (int row = 0; row < Layout.Rows; row++)
            {
                int index = (ArenaTab ? 0 : page * Layout.Rows) + row;
                if (index < count && layout.Row(row).Contains(mouse))
                    Select(index);
            }
            return;
        }

        for (int i = ArenaTab ? DistanceSlider : 0; i < SliderCount; i++)
        {
            if (!layout.Slider(i, editingColor >= 0).Contains(mouse))
                continue;
            if (input.LeftPressed)
                drag = i;
            Adjust(layout, i, mouse.X, input.LeftPressed ? 0 : wheel);
            return;
        }

        if (!input.LeftPressed)
            return;
        if (layout.Close.Contains(mouse))
            SetVisible(false);
        else if (layout.Basic.Contains(mouse))
            SetVisible(true);
        else if (layout.Arena.Contains(mouse))
            OpenArenaPanel();
        else if (layout.Pause.Contains(mouse))
            Current.Paused = !Current.Paused;
        else if (layout.Reset.Contains(mouse))
        {
            Current.Reset();
            if (ArenaTab)
                distance = 120f;
        }
        else if (layout.Copy.Contains(mouse))
            CopyCode();
        else if (!ArenaTab && layout.PreviousPage.Contains(mouse) && page > 0)
            Select((page - 1) * Layout.Rows);
        else if (
            !ArenaTab
            && layout.NextPage.Contains(mouse)
            && (page + 1) * Layout.Rows < basics.Length
        )
            Select((page + 1) * Layout.Rows);
        else if (layout.Background.Contains(mouse))
        {
            if (ArenaTab)
                day = !day;
            else
                background = (background + 1) % 3;
        }
        else if (ArenaTab && layout.World.Contains(mouse))
            ShowArena(arena.Style);
        else if (!ArenaTab && layout.Sample.Contains(mouse))
            sample = (sample + 1) % 3;
        else if (!ArenaTab && layout.Compare.Contains(mouse))
            compare = !compare;
        else if (layout.Parameters.Contains(mouse))
            editingColor = -1;
        else if (layout.Colors.Contains(mouse) && Current.Colors.Length > 0)
            editingColor = Math.Max(0, editingColor);
        else if (editingColor >= 0)
        {
            for (int i = 0; i < Current.Colors.Length; i++)
                if (layout.ColorSlot(i, Current.Colors.Length).Contains(mouse))
                    editingColor = i;
            for (int i = 0; i < Palette.Length; i++)
                if (layout.Swatch(i).Contains(mouse))
                    Current.SetColor(editingColor, Palette[i]);
            if (layout.RestoreColor.Contains(mouse))
                Current.SetColor(editingColor, null);
        }
    }

    private const int DistanceSlider = -1;
    private int SliderCount =>
        editingColor < 0 ? Current.Sliders.Length
        : Current.Colors[editingColor].HasAlpha ? 4
        : 3;

    private DemoSlider SliderAt(int index) =>
        index == DistanceSlider
            ? new("模拟玩家与边界距离 (px)", 0f, Math.Min(1500f, arena.Radius), 120f, 1f)
        : editingColor < 0 ? Current.Sliders[index]
        : Channels[index];

    private float ValueAt(int index)
    {
        if (index == DistanceSlider)
            return distance;
        if (editingColor < 0)
            return Current.Values[index];
        Color tint = Current.GetColor(editingColor);
        return index switch
        {
            0 => tint.R,
            1 => tint.G,
            2 => tint.B,
            _ => tint.A,
        };
    }

    private void Adjust(Layout layout, int index, int mouseX, int wheel)
    {
        DemoSlider slider = SliderAt(index);
        Rectangle track = layout.Track(index, editingColor >= 0);
        float fraction = Math.Clamp((mouseX - track.X) / (float)track.Width, 0f, 1f);
        float raw =
            wheel == 0
                ? MathHelper.Lerp(slider.Minimum, slider.Maximum, fraction)
                : ValueAt(index) + wheel * slider.Step;
        float value =
            slider.Minimum + MathF.Round((raw - slider.Minimum) / slider.Step) * slider.Step;
        value = Math.Clamp(MathF.Round(value, 2), slider.Minimum, slider.Maximum);
        if (index == DistanceSlider)
            distance = value;
        else if (editingColor >= 0)
        {
            Color tint = Current.GetColor(editingColor);
            switch (index)
            {
                case 0:
                    tint.R = (byte)value;
                    break;
                case 1:
                    tint.G = (byte)value;
                    break;
                case 2:
                    tint.B = (byte)value;
                    break;
                case 3:
                    tint.A = (byte)value;
                    break;
            }
            Current.SetColor(editingColor, tint);
        }
        else
        {
            Current.Values[index] = value;
            if (ArenaTab)
                distance = Math.Min(distance, arena.Radius);
            else if (Entry.AutoFade && index == 0)
                Current.Paused = true;
        }
    }

    private void CopyCode()
    {
        try
        {
            Platform.Get<IClipboard>().Value = ArenaTab
                ? ShaderDemoCode.Arena(
                    arena.Preview,
                    !arena.MainOverride.HasValue,
                    !arena.CoreOverride.HasValue
                )
                : ShaderDemoCode.Sprite(Material);
            copyFailed = false;
        }
        catch (Exception)
        {
            copyFailed = true;
        }
        copyNotice = 1.6f;
    }

    private static Vector2 GetMouse() =>
        // PlayerInput coordinates already include the engine's high-DPI conversion,
        // but unlike Main.mouseX/Y they are not rescaled for the current drawing layer.
        Vector2.Transform(
            new Vector2(PlayerInput.MouseX, PlayerInput.MouseY),
            Matrix.Invert(Main.UIScaleMatrix)
        );

    private void BlockMouseInput()
    {
        Main.LocalPlayer.mouseInterface = true;
        Main.LocalPlayer.controlUseItem = false;
        Main.LocalPlayer.controlUseTile = false;
        Main.mouseLeft = false;
        Main.mouseRight = false;
        if (input.LeftDown || input.OwnsLeft)
            Main.mouseLeftRelease = false;
        if (input.RightDown || input.OwnsRight)
            Main.mouseRightRelease = false;

        // Suppress action edges only for gestures owned by this panel. An external
        // held press that merely passes over the panel keeps its original history.
        if (input.OwnsLeft)
        {
            PlayerInput.Triggers.Current.MouseLeft = false;
            PlayerInput.Triggers.JustPressed.MouseLeft = false;
            PlayerInput.Triggers.JustReleased.MouseLeft = false;
        }
        if (input.OwnsRight)
        {
            PlayerInput.Triggers.Current.MouseRight = false;
            PlayerInput.Triggers.JustPressed.MouseRight = false;
            PlayerInput.Triggers.JustReleased.MouseRight = false;
        }
    }
}
