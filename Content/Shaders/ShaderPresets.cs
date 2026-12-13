using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ScourgeMod.Content.Shaders
{
    /// <summary>
    /// 25 种精灵效果的参数工厂。颜色不预乘；距离为源图像素，时间为秒。
    /// 有限数值会限制到支持范围；NaN 和无穷值会抛出参数异常。
    /// </summary>
    public static class ShaderPresets
    {
        /// <summary>色相单位为度；饱和度、亮度为倍率，范围 0 到 4。</summary>
        public static ShaderSettings HueShift(
            float hueDegrees = 0f,
            float saturation = 1f,
            float brightness = 1f
        ) =>
            new(
                ShaderEffectKind.HueShift,
                new Vector4(
                    Radians(hueDegrees, nameof(hueDegrees)),
                    Range(saturation, 0f, 4f, nameof(saturation)) - 1f,
                    Range(brightness, 0f, 4f, nameof(brightness)) - 1f,
                    0f
                )
            );

        /// <summary>遮罩 RGB 分别指定三个换色区域；不传遮罩时采用源图 RGB。</summary>
        public static ShaderSettings ColorSwap(
            Texture2D mask = null,
            Color? red = null,
            Color? green = null,
            Color? blue = null,
            float blend = 1f,
            float redLuminosity = 0.5f,
            float greenLuminosity = 0.5f,
            float blueLuminosity = 0.5f
        ) =>
            new(
                ShaderEffectKind.ColorSwap,
                new Vector4(
                    Range(redLuminosity, -1f, 1f, nameof(redLuminosity)),
                    Range(greenLuminosity, -1f, 1f, nameof(greenLuminosity)),
                    Range(blueLuminosity, -1f, 1f, nameof(blueLuminosity)),
                    Unit(blend, nameof(blend))
                ),
                color0: ToVector(red, Color.Red),
                color1: ToVector(green, Color.Lime),
                color2: ToVector(blue, Color.Blue),
                auxiliaryTexture: mask
            );

        /// <summary>按当前帧的左上、右上、左下、右下四角生成渐变。</summary>
        public static ShaderSettings Gradient(
            Color? topLeft = null,
            Color? topRight = null,
            Color? bottomLeft = null,
            Color? bottomRight = null,
            float blend = 1f,
            float horizontalPower = 1f,
            float verticalPower = 1f
        ) =>
            new(
                ShaderEffectKind.Gradient,
                new Vector4(
                    Unit(blend, nameof(blend)),
                    Range(horizontalPower, 0.01f, 8f, nameof(horizontalPower)),
                    Range(verticalPower, 0.01f, 8f, nameof(verticalPower)),
                    0f
                ),
                color0: ToVector(topLeft, Color.Red),
                color1: ToVector(topRight, Color.Yellow),
                color2: ToVector(bottomLeft, Color.Blue),
                color3: ToVector(bottomRight, Color.Lime)
            );

        /// <summary>噪声溶解；amount 为 0 时完整，为 1 时完全消失。烧边宽度是噪声阈值差。</summary>
        public static ShaderSettings Fade(
            float amount = 0f,
            Color? edgeColor = null,
            float burnWidth = 0.05f,
            float noiseScale = 1f,
            Texture2D noiseTexture = null
        ) =>
            new(
                ShaderEffectKind.Fade,
                new Vector4(
                    Unit(amount, nameof(amount)),
                    Unit(burnWidth, nameof(burnWidth)),
                    NoiseScale(noiseScale),
                    0f
                ),
                color0: ToVector(edgeColor, Color.Orange),
                noiseTexture: noiseTexture
            );

        /// <summary>外描边宽度 0 到 16 像素；可叠加噪声扰动，速度单位为噪声周期/秒。</summary>
        public static ShaderSettings Outline(
            Color? color = null,
            float width = 1f,
            float opacity = 1f,
            float distortion = 0f,
            float noiseScale = 1f,
            Vector2? noiseSpeed = null,
            Texture2D noiseTexture = null
        ) =>
            new(
                ShaderEffectKind.Outline,
                new Vector4(
                    Range(width, 0f, 16f, nameof(width)),
                    Unit(opacity, nameof(opacity)),
                    Range(distortion, 0f, 16f, nameof(distortion)),
                    NoiseScale(noiseScale)
                ),
                Speed(noiseSpeed, Vector2.Zero, nameof(noiseSpeed)),
                color0: ToVector(color, Color.White),
                noiseTexture: noiseTexture
            );

        /// <summary>增强原图内部 RGB 边缘；thickness 为源图像素，不只是轮廓内侧描边。</summary>
        public static ShaderSettings InnerOutline(
            Color? color = null,
            float thickness = 1f,
            float opacity = 1f,
            float glow = 2f
        ) =>
            new(
                ShaderEffectKind.InnerOutline,
                new Vector4(
                    Range(thickness, 0f, 16f, nameof(thickness)),
                    Unit(opacity, nameof(opacity)),
                    Range(glow, 0f, 10f, nameof(glow)),
                    0f
                ),
                color0: ToVector(color, Color.Cyan)
            );

        /// <summary>发光遮罩提亮，支持滚动噪声；不会产生轮廓外的 bloom 光晕。</summary>
        public static ShaderSettings Glow(
            Color? color = null,
            float intensity = 1f,
            Texture2D mask = null,
            float distortion = 0f,
            float noiseScale = 1f,
            Vector2? noiseSpeed = null,
            Texture2D noiseTexture = null
        ) =>
            new(
                ShaderEffectKind.Glow,
                new Vector4(
                    Range(intensity, 0f, 10f, nameof(intensity)),
                    Range(distortion, 0f, 2f, nameof(distortion)),
                    NoiseScale(noiseScale),
                    0f
                ),
                Speed(noiseSpeed, new Vector2(0f, -0.25f), nameof(noiseSpeed)),
                color0: ToVector(color, Color.White),
                auxiliaryTexture: mask,
                noiseTexture: noiseTexture
            );

        /// <summary>扫光位置和宽度使用当前帧的归一化坐标，角度单位为度。</summary>
        public static ShaderSettings Shine(
            float position = 0.5f,
            Color? color = null,
            float width = 0.1f,
            float angleDegrees = 0f,
            float intensity = 1f
        ) =>
            new(
                ShaderEffectKind.Shine,
                new Vector4(
                    Range(position, -1f, 2f, nameof(position)),
                    Radians(angleDegrees, nameof(angleDegrees)),
                    Range(width, 0.001f, 2f, nameof(width)),
                    Range(intensity, 0f, 10f, nameof(intensity))
                ),
                color0: ToVector(color, Color.White)
            );

        /// <summary>偏移剪影阴影，offset 为源图像素；不计算光源或地面投影。</summary>
        public static ShaderSettings Shadow(
            Vector2? offset = null,
            Color? color = null,
            float opacity = 0.5f
        )
        {
            Vector2 pixels = VectorRange(offset ?? new Vector2(4f, 4f), -64f, 64f, nameof(offset));
            return new ShaderSettings(
                ShaderEffectKind.Shadow,
                new Vector4(pixels, Unit(opacity, nameof(opacity)), 0f),
                color0: ToVector(color, Color.Black)
            );
        }

        /// <summary>按亮度提亮和透明化；不保存历史帧，也不生成运动残影。</summary>
        public static ShaderSettings Ghost(
            float colorBoost = 1f,
            float transparency = 0.2f,
            float blend = 1f
        ) =>
            new(
                ShaderEffectKind.Ghost,
                new Vector4(
                    Range(colorBoost, 0f, 5f, nameof(colorBoost)),
                    Unit(transparency, nameof(transparency)),
                    Unit(blend, nameof(blend)),
                    0f
                )
            );

        /// <summary>全息扫描条纹；spacing 为像素，speed 为像素/秒。</summary>
        public static ShaderSettings Hologram(
            Color? color = null,
            float spacing = 6f,
            float speed = 16f,
            float minAlpha = 0.15f,
            float maxAlpha = 0.8f,
            float blend = 1f
        )
        {
            float minimum = Unit(minAlpha, nameof(minAlpha));
            float maximum = Unit(maxAlpha, nameof(maxAlpha));
            return new ShaderSettings(
                ShaderEffectKind.Hologram,
                new Vector4(
                    Range(spacing, 1f, 512f, nameof(spacing)),
                    Range(speed, -512f, 512f, nameof(speed)),
                    Math.Min(minimum, maximum),
                    Math.Max(minimum, maximum)
                ),
                new Vector4(Unit(blend, nameof(blend)), 0f, 0f, 0f),
                color0: ToVector(color, Color.Cyan)
            );
        }

        /// <summary>分块随机水平错位；displacement 和 blockSize 为像素，speed 为更新次数/秒。</summary>
        public static ShaderSettings Glitch(
            float displacement = 5f,
            float blockSize = 8f,
            float speed = 12f
        ) =>
            new(
                ShaderEffectKind.Glitch,
                new Vector4(
                    Range(displacement, 0f, 32f, nameof(displacement)),
                    Range(blockSize, 1f, 512f, nameof(blockSize)),
                    Range(speed, 0f, 120f, nameof(speed)),
                    0f
                )
            );

        /// <summary>马赛克方块大小为源图像素；alphaCutoff 为透明裁剪阈值，0 保留半透明。</summary>
        public static ShaderSettings Pixel(float blockSize = 4f, float alphaCutoff = 0f) =>
            new(
                ShaderEffectKind.Pixel,
                new Vector4(
                    Range(blockSize, 1f, 128f, nameof(blockSize)),
                    Unit(alphaCutoff, nameof(alphaCutoff)),
                    0f,
                    0f
                )
            );

        /// <summary>固定采样数的单 Pass 模糊，radius 范围 0 到 8 个源图像素。</summary>
        public static ShaderSettings Blur(float radius = 2f) =>
            new(
                ShaderEffectKind.Blur,
                new Vector4(Range(radius, 0f, 8f, nameof(radius)), 0f, 0f, 0f)
            );

        /// <summary>红蓝通道水平分离；offset 为源图像素，fringeAlpha 控制原轮廓外的透明度。</summary>
        public static ShaderSettings TikTok(float offset = 3f, float fringeAlpha = 0.5f) =>
            new(
                ShaderEffectKind.TikTok,
                new Vector4(
                    Range(offset, -32f, 32f, nameof(offset)),
                    Unit(fringeAlpha, nameof(fringeAlpha)),
                    0f,
                    0f
                )
            );

        /// <summary>在当前帧内部循环滚动；speed 为纹理周期/秒，offset 为周期偏移。</summary>
        public static ShaderSettings Scroll(Vector2? speed = null, Vector2? offset = null)
        {
            Vector2 velocity = VectorRange(speed ?? Vector2.UnitX, -50f, 50f, nameof(speed));
            Vector2 phase = VectorRange(offset ?? Vector2.Zero, -1024f, 1024f, nameof(offset));
            return new ShaderSettings(
                ShaderEffectKind.Scroll,
                new Vector4(velocity.X, velocity.Y, phase.X, phase.Y)
            );
        }

        /// <summary>UV 抖动，不移动实体；amplitude 为像素，frequency 为每秒周期，phase 为度。</summary>
        public static ShaderSettings Shake(
            Vector2? amplitude = null,
            float frequency = 4f,
            float phaseDegrees = 0f
        )
        {
            Vector2 pixels = VectorRange(
                amplitude ?? new Vector2(2f, 1f),
                0f,
                32f,
                nameof(amplitude)
            );
            return new ShaderSettings(
                ShaderEffectKind.Shake,
                new Vector4(
                    pixels,
                    Range(frequency, 0f, 120f, nameof(frequency)),
                    Radians(phaseDegrees, nameof(phaseDegrees))
                )
            );
        }

        /// <summary>噪声 UV 扭曲；strength 为像素，noiseSpeed 为噪声周期/秒。</summary>
        public static ShaderSettings Distortion(
            float strength = 3f,
            float noiseScale = 1f,
            Vector2? noiseSpeed = null,
            Texture2D noiseTexture = null
        ) =>
            new(
                ShaderEffectKind.Distortion,
                new Vector4(
                    Range(strength, 0f, 32f, nameof(strength)),
                    NoiseScale(noiseScale),
                    0f,
                    0f
                ),
                Speed(noiseSpeed, new Vector2(0.25f, 0.25f), nameof(noiseSpeed)),
                noiseTexture: noiseTexture
            );

        /// <summary>从四边裁去的比例，各为 0 到 1；对边裁剪比例之和达到 1 时完全裁去。</summary>
        public static ShaderSettings Fill(
            float left = 0f,
            float right = 0f,
            float top = 0f,
            float bottom = 0f
        ) =>
            new(
                ShaderEffectKind.Fill,
                new Vector4(
                    Unit(left, nameof(left)),
                    Unit(right, nameof(right)),
                    Unit(top, nameof(top)),
                    Unit(bottom, nameof(bottom))
                )
            );

        /// <summary>UV 缩放；zoom 大于 1 时放大，center 是当前帧内的归一化中心。</summary>
        public static ShaderSettings Zoom(float zoom = 1f, Vector2? center = null)
        {
            Vector2 pivot = Center(center);
            return new ShaderSettings(
                ShaderEffectKind.Zoom,
                new Vector4(Range(zoom, 0.1f, 10f, nameof(zoom)), pivot.X, pivot.Y, 0f)
            );
        }

        /// <summary>旋涡变形；angle 单位为度，支持正负四圈，radius 为当前帧内的归一化半径。</summary>
        public static ShaderSettings Twist(
            float angleDegrees = 90f,
            float radius = 0.75f,
            Vector2? center = null
        )
        {
            Vector2 pivot = Center(center);
            return new ShaderSettings(
                ShaderEffectKind.Twist,
                new Vector4(
                    MathHelper.ToRadians(Range(angleDegrees, -1440f, 1440f, nameof(angleDegrees))),
                    Range(radius, 0.001f, 3f, nameof(radius)),
                    pivot.X,
                    pivot.Y
                )
            );
        }

        /// <summary>向中心捏缩；amount 为 0 到 0.5，0 时无变形。</summary>
        public static ShaderSettings Pinch(float amount = 0.35f, Vector2? center = null) =>
            Radial(ShaderEffectKind.Pinch, amount, center);

        /// <summary>鱼眼鼓起；amount 为 0 到 0.5，0 时无变形。</summary>
        public static ShaderSettings FishEye(float amount = 0.35f, Vector2? center = null) =>
            Radial(ShaderEffectKind.FishEye, amount, center);

        /// <summary>径向水波；strength、wavelength 为像素，speed 为每秒周期，center 为归一化中心。</summary>
        public static ShaderSettings Wave(
            float strength = 3f,
            float wavelength = 24f,
            float speed = 1f,
            Vector2? center = null
        )
        {
            Vector2 pivot = Center(center);
            return new ShaderSettings(
                ShaderEffectKind.Wave,
                new Vector4(
                    Range(strength, 0f, 32f, nameof(strength)),
                    Range(wavelength, 1f, 1024f, nameof(wavelength)),
                    Range(speed, -50f, 50f, nameof(speed)),
                    0f
                ),
                new Vector4(pivot, 0f, 0f)
            );
        }

        /// <summary>逐帧手绘抖线；strength 为像素，frequency 为图内周期数，framesPerSecond 为更新帧率。</summary>
        public static ShaderSettings HandDrawn(
            float strength = 1f,
            float frequency = 6f,
            float framesPerSecond = 8f
        ) =>
            new(
                ShaderEffectKind.HandDrawn,
                new Vector4(
                    Range(strength, 0f, 16f, nameof(strength)),
                    Range(frequency, 0.1f, 64f, nameof(frequency)),
                    Range(framesPerSecond, 0f, 60f, nameof(framesPerSecond)),
                    0f
                )
            );

        private static ShaderSettings Radial(ShaderEffectKind kind, float amount, Vector2? center)
        {
            Vector2 pivot = Center(center);
            return new ShaderSettings(
                kind,
                new Vector4(Range(amount, 0f, 0.5f, nameof(amount)), pivot.X, pivot.Y, 0f)
            );
        }

        private static Vector2 Center(Vector2? value) =>
            VectorRange(value ?? new Vector2(0.5f), 0f, 1f, "center");

        private static Vector4 Speed(Vector2? value, Vector2 fallback, string name)
        {
            Vector2 speed = VectorRange(value ?? fallback, -50f, 50f, name);
            return new Vector4(speed, 0f, 0f);
        }

        private static Vector2 VectorRange(
            Vector2 value,
            float minimum,
            float maximum,
            string name
        ) => new(Range(value.X, minimum, maximum, name), Range(value.Y, minimum, maximum, name));

        private static Vector4 ToVector(Color? color, Color fallback) =>
            (color ?? fallback).ToVector4();

        private static float NoiseScale(float value) => Range(value, 0.01f, 64f, "noiseScale");

        private static float Unit(float value, string name) => Range(value, 0f, 1f, name);

        private static float Radians(float degrees, string name)
        {
            RequireFinite(degrees, name);
            return MathHelper.ToRadians(degrees % 360f);
        }

        private static float Range(float value, float minimum, float maximum, string name)
        {
            RequireFinite(value, name);
            return Math.Clamp(value, minimum, maximum);
        }

        private static void RequireFinite(float value, string name)
        {
            if (!float.IsFinite(value))
                throw new ArgumentOutOfRangeException(name, "Shader parameters must be finite.");
        }
    }
}
