using System;
using Microsoft.Xna.Framework;

namespace ScourgeMod.Content.Shaders;

/// <summary>仅在预览会话中保留编辑值。每个基础效果独立保存，场地风格共用一组外观参数。</summary>
internal class ShaderDemoValues(DemoSlider[] sliders, DemoColor[] colors)
{
    internal DemoSlider[] Sliders { get; } = sliders;
    internal DemoColor[] Colors { get; } = colors;
    internal float[] Values { get; } = Array.ConvertAll(sliders, s => s.DefaultValue);
    internal Color[] Tints { get; } = Array.ConvertAll(colors, c => c.DefaultValue);
    internal float Seconds;
    internal bool Paused;
    internal bool Reversing;

    internal virtual Color GetColor(int index) => Tints[index];

    internal virtual void SetColor(int index, Color? color) =>
        Tints[index] = color ?? Colors[index].DefaultValue;

    internal void Reset()
    {
        for (int i = 0; i < Sliders.Length; i++)
            Values[i] = Sliders[i].DefaultValue;
        for (int i = 0; i < Colors.Length; i++)
            SetColor(i, null);
        Seconds = 0f;
        Paused = Reversing = false;
    }

    internal void Advance(float elapsed, bool autoFade)
    {
        if (Paused)
            return;
        Seconds += elapsed;
        if (!autoFade)
            return;

        // 每个往返周期 4 秒，在反向前保留一次完整和一次完全溶解的画面。
        Values[0] = Math.Clamp(Values[0] + (Reversing ? -0.5f : 0.5f) * elapsed, 0f, 1f);
        if (Values[0] >= 1f)
            Reversing = true;
        else if (Values[0] <= 0f)
            Reversing = false;
    }
}

internal sealed class ArenaDemoValues : ShaderDemoValues
{
    internal const int PixelIndex = 6;
    internal ArenaStyle Style;
    internal Color? MainOverride;
    internal Color? CoreOverride;
    internal float Radius => Values[0];
    internal int PixelSize
    {
        get => Values[PixelIndex] <= 1f ? 0 : (int)Values[PixelIndex];
        set => Values[PixelIndex] = Math.Max(1, value);
    }

    internal ArenaDemoValues()
        : base(
            [
                new("预览半径 (px)", 400f, 4000f, 2000f, 10f),
                new("靠近灵敏度", 0f, 4f, 1f, 0.05f),
                new("最大外飘 (px)", 0f, 360f, 180f, 1f),
                new("增强距离 (px)", 60f, 1500f, 600f, 10f),
                new("线宽倍率", 0.25f, 4f, 1f, 0.05f),
                new("动画速度", 0f, 8f, 1f, 0.05f),
                new("像素大小", 1f, 8f, Math.Max(1, ArenaBoundary.DefaultPixelSize), 1f),
            ],
            [new("主色", Color.Cyan), new("线芯", Color.White)]
        ) { }

    internal override Color GetColor(int index) =>
        index == 0
            ? MainOverride ?? ArenaBoundary.PresetColor(Style)
            : CoreOverride ?? ArenaBoundary.AutoCore(GetColor(0));

    internal override void SetColor(int index, Color? color)
    {
        if (index == 0)
            MainOverride = color;
        else
            CoreOverride = color;
    }

    internal ArenaBoundary.Ring Preview =>
        new(
            Vector2.Zero,
            Radius,
            GetColor(0),
            GetColor(1),
            Values[1],
            Values[2],
            Values[3],
            Values[4],
            Style,
            Values[5],
            PixelSize
        );

    internal void Show(Vector2 rightEdge)
    {
        ArenaBoundary.Ring ring = Preview;
        ArenaBoundary.Show(
            rightEdge - new Vector2(Radius, 0f),
            Radius,
            MainOverride,
            ring.Sensitivity,
            ring.MaxDrift,
            ring.FadeDistance,
            ring.WidthScale,
            CoreOverride,
            Style,
            ring.Speed,
            PixelSize
        );
    }
}
