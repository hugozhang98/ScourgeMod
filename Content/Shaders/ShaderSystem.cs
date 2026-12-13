using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.ModLoader;

namespace ScourgeMod.Content.Shaders;

/// <summary>Owns the client shader asset and the generated fallback textures.</summary>
public sealed class ShaderSystem : ModSystem
{
    private static Asset<Effect> effectAsset;
    private static Resources resources;

    public override void Load()
    {
        if (!Main.dedServ)
        {
            effectAsset = ModContent.Request<Effect>(
                "ScourgeMod/Content/Shaders/Effects/SpriteEffects",
                AssetRequestMode.ImmediateLoad
            );
        }
    }

    public override void Unload()
    {
        Resources previous = resources;
        resources = null;
        effectAsset = null;
        if (previous != null)
        {
            // These textures belong to this system; the asset repository owns Effect.
            Main.QueueMainThreadAction(previous.Dispose);
        }
    }

    internal static Resources GetResources()
    {
        if (Main.dedServ)
            throw new InvalidOperationException(
                "Shader resources are unavailable on a dedicated server."
            );
        if (effectAsset == null)
            throw new InvalidOperationException("ShaderSystem has not been loaded.");
        // Draw is called on the graphics thread, so fallback GPU textures are created
        // here rather than on tModLoader's background mod-loading thread.
        return resources ??= new Resources(effectAsset.Value);
    }

    internal sealed class Resources : IDisposable
    {
        internal readonly Effect Effect;
        internal readonly EffectParameter Frame;
        internal readonly EffectParameter TextureSize;
        internal readonly EffectParameter Padding;
        internal readonly EffectParameter Time;
        internal readonly EffectParameter AuxIsSource;
        internal readonly EffectParameter Image;
        internal readonly EffectParameter Auxiliary;
        internal readonly EffectParameter NoiseImage;
        internal readonly EffectParameter[] Parameters = new EffectParameter[4];
        internal readonly EffectParameter[] Colors = new EffectParameter[4];
        internal readonly EffectTechnique[] Techniques;
        internal readonly Texture2D White;
        internal readonly Texture2D Noise;

        internal Resources(Effect effect)
        {
            Effect = effect;
            ShaderEffectKind[] kinds = Enum.GetValues<ShaderEffectKind>();
            Techniques = new EffectTechnique[kinds.Length];
            foreach (ShaderEffectKind kind in kinds)
            {
                Techniques[(int)kind] =
                    effect.Techniques[kind.ToString()]
                    ?? throw new InvalidOperationException($"Missing shader technique: {kind}.");
            }
            Frame = effect.Parameters["uFrame"];
            TextureSize = effect.Parameters["uTextureSize"];
            Padding = effect.Parameters["uPadding"];
            Time = effect.Parameters["uTime"];
            AuxIsSource = effect.Parameters["uAuxIsSource"];
            Image = effect.Parameters["uImage0"];
            Auxiliary = effect.Parameters["uAuxiliary"];
            NoiseImage = effect.Parameters["uNoise"];
            for (int i = 0; i < 4; i++)
            {
                Parameters[i] = effect.Parameters[$"uParameters{i}"];
                Colors[i] = effect.Parameters[$"uColor{i}"];
            }

            GraphicsDevice device = Main.instance.GraphicsDevice;
            White = new Texture2D(device, 1, 1);
            White.SetData(new[] { Color.White });

            const int size = 64;
            Color[] pixels = new Color[size * size];
            uint state = 0x7A2D9B31u;
            for (int i = 0; i < pixels.Length; i++)
            {
                state ^= state << 13;
                state ^= state >> 17;
                state ^= state << 5;
                byte value = (byte)(state >> 24);
                pixels[i] = new Color(value, value, value, (byte)255);
            }
            Noise = new Texture2D(device, size, size);
            Noise.SetData(pixels);
        }

        public void Dispose()
        {
            White.Dispose();
            Noise.Dispose();
        }
    }
}
