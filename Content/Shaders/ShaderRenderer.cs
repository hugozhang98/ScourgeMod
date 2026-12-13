using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;

namespace ScourgeMod.Content.Shaders;

/// <summary>
/// The SpriteBatch configuration to resume after drawing a shader sprite.
/// Supply the actual state when drawing from a custom render pass.
/// </summary>
public readonly record struct ShaderBatchState
{
    public SpriteSortMode SortMode { get; init; } = SpriteSortMode.Deferred;
    public BlendState BlendState { get; init; } = BlendState.AlphaBlend;
    public SamplerState SamplerState { get; init; } = SamplerState.LinearClamp;
    public DepthStencilState DepthStencilState { get; init; } = DepthStencilState.None;
    public RasterizerState RasterizerState { get; init; } = RasterizerState.CullCounterClockwise;
    public Effect Effect { get; init; }
    public Matrix TransformMatrix { get; init; } = Matrix.Identity;

    public ShaderBatchState() { }

    /// <summary>The usual world sprite state, including the current camera zoom.</summary>
    public static ShaderBatchState World =>
        new()
        {
            SamplerState = Main.DefaultSamplerState,
            RasterizerState = Main.Rasterizer,
            TransformMatrix = Main.GameViewMatrix.TransformationMatrix,
        };

    /// <summary>The usual interface sprite state, including the current UI scale.</summary>
    public static ShaderBatchState UI => new() { TransformMatrix = Main.UIScaleMatrix };

    internal void Begin(SpriteBatch spriteBatch)
    {
        spriteBatch.Begin(
            SortMode,
            BlendState,
            SamplerState,
            DepthStencilState,
            RasterizerState,
            Effect,
            TransformMatrix
        );
    }
}

/// <summary>Draws the shader presets from an already begun SpriteBatch.</summary>
public static class ShaderRenderer
{
    /// <summary>
    /// Draws one sprite, then resumes the specified SpriteBatch state. Position is in the
    /// coordinates of transform; subtract Main.screenPosition for a world drawing hook.
    /// Pixel distances in settings and padding refer to unscaled source-frame pixels.
    /// This method must run on the graphics thread and is a no-op on dedicated servers.
    /// </summary>
    public static void Draw(
        SpriteBatch spriteBatch,
        Texture2D texture,
        Vector2 position,
        ShaderSettings settings,
        Rectangle? sourceRectangle = null,
        Color? color = null,
        float rotation = 0f,
        Vector2? origin = null,
        Vector2? scale = null,
        SpriteEffects effects = SpriteEffects.None,
        float layerDepth = 0f,
        ShaderBatchState? restoreState = null,
        Matrix? transform = null,
        float? timeSeconds = null,
        SamplerState sampler = null,
        Vector2? padding = null
    )
    {
        if (Main.dedServ)
            return;

        ArgumentNullException.ThrowIfNull(spriteBatch);
        ArgumentNullException.ThrowIfNull(texture);
        ObjectDisposedException.ThrowIf(texture.IsDisposed, texture);

        Rectangle frame = sourceRectangle ?? texture.Bounds;
        if (
            frame.Width <= 0
            || frame.Height <= 0
            || frame.X < 0
            || frame.Y < 0
            || frame.Right > texture.Width
            || frame.Bottom > texture.Height
        )
            throw new ArgumentOutOfRangeException(
                nameof(sourceRectangle),
                "The source frame must lie inside the texture."
            );
        if (!Enum.IsDefined(settings.Kind))
            throw new ArgumentOutOfRangeException(nameof(settings), "Unknown shader effect.");

        Vector2 drawScale = scale ?? Vector2.One;
        Vector2 drawOrigin = origin ?? Vector2.Zero;
        float seconds = timeSeconds ?? Main.GlobalTimeWrappedHourly;
        Vector2 border = padding ?? GetPadding(settings);
        RequireFinite(position, nameof(position));
        RequireFinite(drawScale, nameof(scale));
        RequireFinite(drawOrigin, nameof(origin));
        RequireFinite(border, nameof(padding));
        if (border.X < 0f || border.Y < 0f)
            throw new ArgumentOutOfRangeException(nameof(padding), "Padding must be nonnegative.");
        if (!float.IsFinite(rotation) || !float.IsFinite(layerDepth) || !float.IsFinite(seconds))
            throw new ArgumentOutOfRangeException(
                nameof(rotation),
                "Rotation, depth, and time must be finite."
            );
        if (drawScale.X == 0f || drawScale.Y == 0f)
            return;

        ShaderSystem.Resources resources = ShaderSystem.GetResources();
        Effect effect = resources.Effect;
        EffectTechnique technique = resources.Techniques[(int)settings.Kind];
        ShaderBatchState resume = restoreState ?? ShaderBatchState.World;
        Matrix drawTransform = transform ?? resume.TransformMatrix;
        SamplerState drawSampler = sampler ?? SamplerState.PointClamp;
        Vector2 frameSize = new(frame.Width, frame.Height);
        Vector2 textureSize = new(texture.Width, texture.Height);
        Vector2 expandedSize = frameSize + border * 2f;
        Vector2 quadScale = drawScale * expandedSize / textureSize;
        Vector2 quadOrigin = (drawOrigin + border) * textureSize / expandedSize;
        Texture2D auxiliary =
            settings.AuxiliaryTexture
            ?? (settings.Kind == ShaderEffectKind.ColorSwap ? texture : resources.White);
        Texture2D noise = settings.NoiseTexture ?? resources.Noise;
        ObjectDisposedException.ThrowIf(auxiliary.IsDisposed, auxiliary);
        ObjectDisposedException.ThrowIf(noise.IsDisposed, noise);

        GraphicsDevice device = spriteBatch.GraphicsDevice;
        Texture previousAuxiliary = device.Textures[1];
        Texture previousNoise = device.Textures[2];
        SamplerState previousAuxiliarySampler = device.SamplerStates[1];
        SamplerState previousNoiseSampler = device.SamplerStates[2];

        spriteBatch.End();
        bool shaderBatchStarted = false;
        try
        {
            effect.CurrentTechnique = technique;
            resources.Frame?.SetValue(
                new Vector4(
                    frame.X / textureSize.X,
                    frame.Y / textureSize.Y,
                    frame.Width / textureSize.X,
                    frame.Height / textureSize.Y
                )
            );
            resources.TextureSize?.SetValue(textureSize);
            resources.Padding?.SetValue(border);
            resources.Time?.SetValue(seconds);
            resources.AuxIsSource?.SetValue(ReferenceEquals(auxiliary, texture) ? 1f : 0f);
            resources.Image?.SetValue(texture);
            resources.Auxiliary?.SetValue(auxiliary);
            resources.NoiseImage?.SetValue(noise);
            resources.Parameters[0]?.SetValue(settings.Parameters0);
            resources.Parameters[1]?.SetValue(settings.Parameters1);
            resources.Parameters[2]?.SetValue(settings.Parameters2);
            resources.Parameters[3]?.SetValue(settings.Parameters3);
            resources.Colors[0]?.SetValue(settings.Color0);
            resources.Colors[1]?.SetValue(settings.Color1);
            resources.Colors[2]?.SetValue(settings.Color2);
            resources.Colors[3]?.SetValue(settings.Color3);

            spriteBatch.Begin(
                SpriteSortMode.Immediate,
                BlendState.AlphaBlend,
                drawSampler,
                DepthStencilState.None,
                resume.RasterizerState,
                effect,
                drawTransform
            );
            shaderBatchStarted = true;
            device.SamplerStates[1] = ReferenceEquals(auxiliary, texture)
                ? drawSampler
                : SamplerState.LinearClamp;
            device.SamplerStates[2] = SamplerState.LinearWrap;
            // The complete texture supplies a 0..1 UV rectangle. The pixel shader remaps
            // this rectangle to the selected frame, including its transparent border.
            spriteBatch.Draw(
                texture,
                position,
                null,
                color ?? Color.White,
                rotation,
                quadOrigin,
                quadScale,
                effects,
                layerDepth
            );
        }
        finally
        {
            if (shaderBatchStarted)
                spriteBatch.End();
            device.Textures[1] = previousAuxiliary;
            device.Textures[2] = previousNoise;
            device.SamplerStates[1] = previousAuxiliarySampler;
            device.SamplerStates[2] = previousNoiseSampler;
            resume.Begin(spriteBatch);
        }
    }

    internal static Vector2 GetPadding(ShaderSettings settings)
    {
        Vector4 p = settings.Parameters0;
        Vector2 border = settings.Kind switch
        {
            ShaderEffectKind.Outline => new Vector2(p.X + p.Z),
            ShaderEffectKind.Shadow => new Vector2(Math.Abs(p.X), Math.Abs(p.Y)),
            ShaderEffectKind.TikTok => new Vector2(Math.Abs(p.X), 0f),
            ShaderEffectKind.Blur => new Vector2(p.X),
            ShaderEffectKind.Shake => new Vector2(Math.Abs(p.X), Math.Abs(p.Y)),
            ShaderEffectKind.Glitch => new Vector2(p.X, 0f),
            ShaderEffectKind.Distortion or ShaderEffectKind.Wave or ShaderEffectKind.HandDrawn =>
                new Vector2(p.X),
            _ => Vector2.Zero,
        };
        return new Vector2((float)Math.Ceiling(border.X), (float)Math.Ceiling(border.Y));
    }

    private static void RequireFinite(Vector2 value, string name)
    {
        if (!float.IsFinite(value.X) || !float.IsFinite(value.Y))
            throw new ArgumentOutOfRangeException(name, "Vector components must be finite.");
    }
}
