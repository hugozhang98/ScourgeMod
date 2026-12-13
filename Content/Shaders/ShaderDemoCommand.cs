using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;

namespace ScourgeMod.Content.Shaders;

/// <summary>开发用客户端效果预览入口，不分配全局快捷键。</summary>
public sealed class ShaderDemoCommand : ModCommand
{
    public override string Command => "shaderdemo";
    public override CommandType Type => CommandType.Chat;
    public override string Usage => "/shaderdemo [on|off|help|arena [panel|风格|next|prev|list]]";
    public override string Description => "实时预览和调整 25 种基础 Shader 与 9 种场地 Shader。";

    public override void Action(CommandCaller caller, string input, string[] args)
    {
        if (Main.dedServ)
            return;

        ShaderDemoSystem demo = ModContent.GetInstance<ShaderDemoSystem>();
        if (args.Length > 0 && IsArgument(args[0], "arena"))
        {
            HandleArena(caller, demo, args);
            return;
        }
        if (args.Length == 1 && IsArgument(args[0], "help"))
        {
            caller.Reply(Usage, Color.Cyan);
            caller.Reply(
                "/shaderdemo 打开基础 Shader，/shaderdemo arena panel 打开场地 Shader。",
                Color.Cyan
            );
            caller.Reply("/shaderdemo arena 进入世界预览，/shaderdemo off 关闭预览。", Color.Cyan);
            return;
        }

        if (args.Length == 0)
            demo.SetVisible(!demo.Visible);
        else if (args.Length == 1 && IsArgument(args[0], "on"))
            demo.SetVisible(true);
        else if (args.Length == 1 && IsArgument(args[0], "off"))
            demo.SetVisible(false);
        else
        {
            caller.Reply(Usage, Color.Orange);
            return;
        }

        caller.Reply(
            demo.Visible ? "Shader 预览已打开，按 Esc 关闭。" : "所有 Shader 预览已关闭。",
            Color.Cyan
        );
    }

    private void HandleArena(CommandCaller caller, ShaderDemoSystem demo, string[] args)
    {
        if (args.Length == 1)
        {
            if (demo.ToggleArena())
                ReplyArena(caller, demo);
            else
                caller.Reply("场地边界预览已关闭。", Color.Cyan);
            return;
        }

        if (args.Length != 2)
        {
            caller.Reply(Usage, Color.Orange);
            return;
        }

        string option = args[1];
        if (IsArgument(option, "panel"))
        {
            demo.OpenArenaPanel();
            return;
        }
        if (IsArgument(option, "list"))
        {
            ArenaStyle[] styles = Enum.GetValues<ArenaStyle>();
            string[] names = Array.ConvertAll(styles, DescribeStyle);
            caller.Reply(string.Join("、", names), Color.Cyan);
            caller.Reply("输入 /shaderdemo arena blood 预览，再用工具条切换风格。", Color.Cyan);
            return;
        }

        if (IsArgument(option, "next") || IsArgument(option, "prev"))
            demo.CycleArena(IsArgument(option, "next"));
        else if (
            Enum.TryParse(option, true, out ArenaStyle style)
            && Enum.IsDefined(style)
            && IsArgument(option, style.ToString())
        )
            demo.ShowArena(style);
        else
        {
            caller.Reply("未知场地风格。输入 /shaderdemo arena list 查看。", Color.Orange);
            return;
        }

        ReplyArena(caller, demo);
    }

    private static void ReplyArena(CommandCaller caller, ShaderDemoSystem demo) =>
        caller.Reply(
            $"正在预览{DescribeStyle(demo.ArenaPreviewStyle)}。点击底部「调参数」调色，Esc 关闭。",
            Color.Cyan
        );

    private static bool IsArgument(string value, string expected) =>
        string.Equals(value, expected, StringComparison.OrdinalIgnoreCase);

    internal static string StyleName(ArenaStyle style) =>
        style switch
        {
            ArenaStyle.Mist => "光雾",
            ArenaStyle.Blood => "血浆",
            ArenaStyle.Cyber => "赛博",
            ArenaStyle.Lightning => "雷暴",
            ArenaStyle.Runes => "符文",
            ArenaStyle.Ice => "冰晶",
            ArenaStyle.Spectral => "幽魂",
            ArenaStyle.Lava => "熔岩",
            ArenaStyle.Void => "虚空",
            _ => style.ToString(),
        };

    internal static string DescribeStyle(ArenaStyle style) =>
        $"{StyleName(style)}({style.ToString().ToLowerInvariant()})";
}
