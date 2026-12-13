using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ScourgeMod.Content.Shaders
{
    /// <summary>
    /// 一次绘制的不可变材质参数。使用 <see cref="ShaderPresets"/> 创建；默认值表示不改变颜色。
    /// 颜色向量未经预乘，像素参数以 sourceRectangle 中的源图像素为单位。
    /// </summary>
    public readonly record struct ShaderSettings
    {
        public ShaderEffectKind Kind { get; }
        public Vector4 Parameters0 { get; }
        public Vector4 Parameters1 { get; }
        public Vector4 Parameters2 { get; }
        public Vector4 Parameters3 { get; }
        public Vector4 Color0 { get; }
        public Vector4 Color1 { get; }
        public Vector4 Color2 { get; }
        public Vector4 Color3 { get; }

        /// <summary>区域换色遮罩或发光遮罩；空值采用绘制器提供的默认纹理。</summary>
        public Texture2D AuxiliaryTexture { get; }

        /// <summary>溶解、描边、发光和扭曲使用的噪声；空值采用内置噪声。</summary>
        public Texture2D NoiseTexture { get; }

        internal ShaderSettings(
            ShaderEffectKind kind,
            Vector4 parameters0 = default,
            Vector4 parameters1 = default,
            Vector4 parameters2 = default,
            Vector4 parameters3 = default,
            Vector4 color0 = default,
            Vector4 color1 = default,
            Vector4 color2 = default,
            Vector4 color3 = default,
            Texture2D auxiliaryTexture = null,
            Texture2D noiseTexture = null
        )
        {
            if ((uint)kind > (uint)ShaderEffectKind.HandDrawn)
                throw new ArgumentOutOfRangeException(nameof(kind));

            ValidateVector(parameters0, nameof(parameters0));
            ValidateVector(parameters1, nameof(parameters1));
            ValidateVector(parameters2, nameof(parameters2));
            ValidateVector(parameters3, nameof(parameters3));
            ValidateVector(color0, nameof(color0));
            ValidateVector(color1, nameof(color1));
            ValidateVector(color2, nameof(color2));
            ValidateVector(color3, nameof(color3));

            Kind = kind;
            Parameters0 = parameters0;
            Parameters1 = parameters1;
            Parameters2 = parameters2;
            Parameters3 = parameters3;
            Color0 = color0;
            Color1 = color1;
            Color2 = color2;
            Color3 = color3;
            AuxiliaryTexture = auxiliaryTexture;
            NoiseTexture = noiseTexture;
        }

        private static void ValidateVector(Vector4 value, string name)
        {
            if (
                !float.IsFinite(value.X)
                || !float.IsFinite(value.Y)
                || !float.IsFinite(value.Z)
                || !float.IsFinite(value.W)
            )
                throw new ArgumentOutOfRangeException(name, "Shader parameters must be finite.");
        }
    }
}
