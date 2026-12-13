using System;
using Microsoft.Xna.Framework;

namespace ScourgeMod.Content.Shaders;

internal readonly record struct DemoSlider(
    string Label,
    float Minimum,
    float Maximum,
    float DefaultValue,
    float Step
);

internal readonly record struct DemoColor(string Label, Color DefaultValue, bool HasAlpha = true);

internal sealed record ShaderDemoEntry(
    string ChineseName,
    string EnglishName,
    string Description,
    DemoSlider[] Sliders,
    DemoColor[] Colors,
    Func<float[], Color[], float, ShaderSettings> Create,
    bool AutoFade = false
);

/// <summary>基础 Shader 面板。每项的数值和颜色按控件顺序传给对应的预设工厂。</summary>
internal static class ShaderDemoCatalog
{
    private static DemoSlider Unit(string label, float value = 1f) =>
        new(label, 0f, 1f, value, 0.01f);

    private static DemoSlider NoiseScale => new("噪声缩放", 0.01f, 8f, 1f, 0.01f);
    private static DemoSlider CenterX => Unit("中心 X", 0.5f);
    private static DemoSlider CenterY => Unit("中心 Y", 0.5f);

    internal static readonly ShaderDemoEntry[] Entries =
    {
        new(
            "色相",
            nameof(ShaderPresets.HueShift),
            "色相随时间旋转，转速设为 0 可固定色相。",
            [
                new("基础色相", 0f, 360f, 0f, 1f),
                new("饱和度", 0f, 4f, 1f, 0.01f),
                new("亮度", 0f, 4f, 1f, 0.01f),
                new("转速", -180f, 180f, 35f, 1f),
            ],
            [],
            (v, _, t) => ShaderPresets.HueShift(v[0] + t * v[3], v[1], v[2])
        ),
        new(
            "区域换色",
            nameof(ShaderPresets.ColorSwap),
            "按原图的红、绿、蓝三个通道分别替换颜色。",
            [
                Unit("混合比例"),
                new("红区亮度", -1f, 1f, 0.5f, 0.01f),
                new("绿区亮度", -1f, 1f, 0.5f, 0.01f),
                new("蓝区亮度", -1f, 1f, 0.5f, 0.01f),
            ],
            [
                new("红区", Color.HotPink, false),
                new("绿区", Color.Orange, false),
                new("蓝区", Color.Cyan, false),
            ],
            (v, c, _) =>
                ShaderPresets.ColorSwap(
                    red: c[0],
                    green: c[1],
                    blue: c[2],
                    blend: v[0],
                    redLuminosity: v[1],
                    greenLuminosity: v[2],
                    blueLuminosity: v[3]
                )
        ),
        new(
            "四角渐变",
            nameof(ShaderPresets.Gradient),
            "分别设置四个角的颜色，用指数调节过渡。",
            [
                Unit("混合比例", 0.8f),
                new("水平指数", 0.01f, 8f, 1f, 0.01f),
                new("垂直指数", 0.01f, 8f, 1f, 0.01f),
            ],
            [
                new("左上", Color.Red, false),
                new("右上", Color.Yellow, false),
                new("左下", Color.Blue, false),
                new("右下", Color.Lime, false),
            ],
            (v, c, _) => ShaderPresets.Gradient(c[0], c[1], c[2], c[3], v[0], v[1], v[2])
        ),
        new(
            "溶解",
            nameof(ShaderPresets.Fade),
            "播放时往返溶解，调节溶解量可暂停。",
            [Unit("溶解量", 0f), Unit("烧边宽度", 0.08f), NoiseScale],
            [new("烧边", Color.OrangeRed)],
            (v, c, _) => ShaderPresets.Fade(v[0], c[0], v[1], v[2]),
            AutoFade: true
        ),
        new(
            "外描边",
            nameof(ShaderPresets.Outline),
            "沿透明轮廓向外描边，扰动设为 0 可去掉噪声。",
            [
                new("描边宽度", 0f, 16f, 2f, 0.1f),
                Unit("不透明度"),
                new("扰动幅度", 0f, 16f, 0.8f, 0.1f),
                NoiseScale,
                new("噪声速度 X", -2f, 2f, 0.2f, 0.01f),
                new("噪声速度 Y", -2f, 2f, 0.1f, 0.01f),
            ],
            [new("描边", Color.Cyan)],
            (v, c, _) =>
                ShaderPresets.Outline(c[0], v[0], v[1], v[2], v[3], new Vector2(v[4], v[5]))
        ),
        new(
            "内部边缘",
            nameof(ShaderPresets.InnerOutline),
            "提亮轮廓和图像内部颜色变化的边缘。",
            [
                new("边缘亮度", 0f, 10f, 2f, 0.05f),
                new("边缘厚度", 0f, 16f, 1f, 0.1f),
                Unit("不透明度"),
            ],
            [new("边缘", Color.Cyan)],
            (v, c, _) => ShaderPresets.InnerOutline(c[0], v[1], v[2], v[0])
        ),
        new(
            "发光贴图",
            nameof(ShaderPresets.Glow),
            "用滚动噪声提亮轮廓内的像素。",
            [
                new("发光强度", 0f, 10f, 1f, 0.05f),
                new("扰动幅度", 0f, 2f, 1f, 0.01f),
                NoiseScale,
                new("噪声速度 X", -2f, 2f, 0f, 0.01f),
                new("噪声速度 Y", -2f, 2f, -0.25f, 0.01f),
            ],
            [new("发光", new Color(70, 180, 255))],
            (v, c, _) =>
                ShaderPresets.Glow(
                    c[0],
                    v[0],
                    distortion: v[1],
                    noiseScale: v[2],
                    noiseSpeed: new Vector2(v[3], v[4])
                )
        ),
        new(
            "扫光",
            nameof(ShaderPresets.Shine),
            "光带来回扫过图像，幅度设为 0 可固定位置。",
            [
                new("光带宽度", 0.01f, 2f, 0.12f, 0.01f),
                new("光带中心", -1f, 2f, 0.5f, 0.01f),
                new("角度", -180f, 180f, 0f, 1f),
                new("亮度", 0f, 10f, 1.5f, 0.05f),
                Unit("扫动幅度", 0.65f),
                new("扫动速度", 0f, 8f, 1.4f, 0.05f),
            ],
            [new("光带", Color.White)],
            (v, c, t) =>
                ShaderPresets.Shine(v[1] + v[4] * MathF.Sin(t * v[5]), c[0], v[0], v[2], v[3])
        ),
        new(
            "偏移阴影",
            nameof(ShaderPresets.Shadow),
            "复制剪影，向右、向下偏移用正值。",
            [
                new("水平偏移", -24f, 24f, 7f, 0.05f),
                new("垂直偏移", -24f, 24f, 4.55f, 0.05f),
                Unit("不透明度", 0.7f),
            ],
            [new("阴影", Color.Black)],
            (v, c, _) => ShaderPresets.Shadow(new Vector2(v[0], v[1]), c[0], v[2])
        ),
        new(
            "幽灵化",
            nameof(ShaderPresets.Ghost),
            "随亮度改变透明度并提亮图像。",
            [Unit("透明阈值", 0.2f), new("亮度增益", 0f, 5f, 1f, 0.01f), Unit("混合比例")],
            [],
            (v, _, _) => ShaderPresets.Ghost(v[1], v[0], v[2])
        ),
        new(
            "全息条纹",
            nameof(ShaderPresets.Hologram),
            "扫描条纹在两档不透明度之间变化。",
            [
                new("条纹间距", 1f, 64f, 6f, 1f),
                new("滚动速度", -128f, 128f, 16f, 1f),
                Unit("不透明度 A", 0.15f),
                Unit("不透明度 B", 0.8f),
                Unit("混合比例"),
            ],
            [new("条纹", Color.Cyan)],
            (v, c, _) => ShaderPresets.Hologram(c[0], v[0], v[1], v[2], v[3], v[4])
        ),
        new(
            "故障错位",
            nameof(ShaderPresets.Glitch),
            "按时间随机选取横向条块并错位。",
            [
                new("错位幅度", 0f, 24f, 7f, 0.1f),
                new("条块高度", 1f, 64f, 8f, 1f),
                new("每秒刷新", 0f, 60f, 12f, 1f),
            ],
            [],
            (v, _, _) => ShaderPresets.Glitch(v[0], v[1], v[2])
        ),
        new(
            "像素化",
            nameof(ShaderPresets.Pixel),
            "按方块取样，再裁掉低于阈值的半透明像素。",
            [new("方块大小", 1f, 64f, 4f, 1f), Unit("裁剪阈值", 0f)],
            [],
            (v, _, _) => ShaderPresets.Pixel(v[0], v[1])
        ),
        new(
            "模糊",
            nameof(ShaderPresets.Blur),
            "用周围的像素柔化图像。",
            [new("模糊半径", 0f, 8f, 2f, 0.1f)],
            [],
            (v, _, _) => ShaderPresets.Blur(v[0])
        ),
        new(
            "红蓝色散",
            nameof(ShaderPresets.TikTok),
            "让红蓝通道向相反方向偏移。",
            [new("通道偏移", -24f, 24f, 3f, 0.1f), Unit("边缘强度", 0.5f)],
            [],
            (v, _, _) => ShaderPresets.TikTok(v[0], v[1])
        ),
        new(
            "纹理滚动",
            nameof(ShaderPresets.Scroll),
            "在当前帧内循环滚动，偏移 1 代表一个周期。",
            [
                new("水平速度", -2f, 2f, 0.35f, 0.01f),
                new("垂直速度", -2f, 2f, 0.1f, 0.01f),
                Unit("水平偏移", 0f),
                Unit("垂直偏移", 0f),
            ],
            [],
            (v, _, _) => ShaderPresets.Scroll(new Vector2(v[0], v[1]), new Vector2(v[2], v[3]))
        ),
        new(
            "纹理抖动",
            nameof(ShaderPresets.Shake),
            "沿两个方向抖动纹理，实体碰撞箱保持原位。",
            [
                new("水平振幅", 0f, 24f, 3f, 0.1f),
                new("垂直振幅", 0f, 24f, 1.8f, 0.1f),
                new("频率", 0f, 30f, 3f, 0.1f),
                new("起始相位", 0f, 360f, 0f, 1f),
            ],
            [],
            (v, _, _) => ShaderPresets.Shake(new Vector2(v[0], v[1]), v[2], v[3])
        ),
        new(
            "噪声扭曲",
            nameof(ShaderPresets.Distortion),
            "用滚动噪声扰动图像中的采样位置。",
            [
                new("扭曲幅度", 0f, 24f, 4f, 0.1f),
                NoiseScale,
                new("噪声速度 X", -2f, 2f, 0.25f, 0.01f),
                new("噪声速度 Y", -2f, 2f, 0.25f, 0.01f),
            ],
            [],
            (v, _, _) => ShaderPresets.Distortion(v[0], v[1], new Vector2(v[2], v[3]))
        ),
        new(
            "四向裁剪",
            nameof(ShaderPresets.Fill),
            "从四边裁去，对边比例之和达到 1 时全部隐藏。",
            [
                Unit("底部裁剪", 0.35f),
                Unit("顶部裁剪", 0f),
                Unit("左侧裁剪", 0f),
                Unit("右侧裁剪", 0f),
            ],
            [],
            (v, _, _) => ShaderPresets.Fill(left: v[2], right: v[3], top: v[1], bottom: v[0])
        ),
        new(
            "中心缩放",
            nameof(ShaderPresets.Zoom),
            "围绕指定中心缩放，倍率大于 1 时放大。",
            [new("缩放倍率", 0.1f, 5f, 1.4f, 0.01f), CenterX, CenterY],
            [],
            (v, _, _) => ShaderPresets.Zoom(v[0], new Vector2(v[1], v[2]))
        ),
        new(
            "旋涡",
            nameof(ShaderPresets.Twist),
            "越靠中心旋转越强，摆幅设为 0 可固定角度。",
            [
                new("基础角度", -720f, 720f, 110f, 1f),
                new("作用半径", 0.01f, 3f, 0.75f, 0.01f),
                CenterX,
                CenterY,
                new("摆幅", 0f, 180f, 25f, 1f),
                new("摆动速度", 0f, 8f, 0.8f, 0.05f),
            ],
            [],
            (v, _, t) =>
                ShaderPresets.Twist(
                    v[0] + MathF.Sin(t * v[5]) * v[4],
                    v[1],
                    new Vector2(v[2], v[3])
                )
        ),
        new(
            "中心捏缩",
            nameof(ShaderPresets.Pinch),
            "图像向指定中心收缩，强度为 0 时恢复原图。",
            [new("捏缩强度", 0f, 0.5f, 0.3f, 0.01f), CenterX, CenterY],
            [],
            (v, _, _) => ShaderPresets.Pinch(v[0], new Vector2(v[1], v[2]))
        ),
        new(
            "鱼眼",
            nameof(ShaderPresets.FishEye),
            "图像从指定中心向外鼓起。",
            [new("鱼眼强度", 0f, 0.5f, 0.3f, 0.01f), CenterX, CenterY],
            [],
            (v, _, _) => ShaderPresets.FishEye(v[0], new Vector2(v[1], v[2]))
        ),
        new(
            "径向水波",
            nameof(ShaderPresets.Wave),
            "波纹从中心向外传播，速度为负时向内收拢。",
            [
                new("波纹振幅", 0f, 24f, 3f, 0.1f),
                new("波长", 1f, 128f, 24f, 1f),
                new("传播速度", -8f, 8f, 1f, 0.05f),
                CenterX,
                CenterY,
            ],
            [],
            (v, _, _) => ShaderPresets.Wave(v[0], v[1], v[2], new Vector2(v[3], v[4]))
        ),
        new(
            "手绘抖线",
            nameof(ShaderPresets.HandDrawn),
            "按指定帧率改变纹理偏移，模拟手绘线条抖动。",
            [
                new("抖线幅度", 0f, 16f, 1f, 0.1f),
                new("波纹密度", 0.1f, 32f, 6f, 0.1f),
                new("每秒帧数", 0f, 60f, 8f, 1f),
            ],
            [],
            (v, _, _) => ShaderPresets.HandDrawn(v[0], v[1], v[2])
        ),
    };
}
