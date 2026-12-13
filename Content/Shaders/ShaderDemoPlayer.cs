using Terraria.ModLoader;

namespace ScourgeMod.Content.Shaders;

/// <summary>Stops player controls from re-enabling a mouse action captured by the demo.</summary>
public sealed class ShaderDemoPlayer : ModPlayer
{
    public override void SetControls()
    {
        if (ModContent.GetInstance<ShaderDemoSystem>().BlocksGameplayMouse)
        {
            Player.mouseInterface = true;
            Player.controlUseItem = false;
            Player.controlUseTile = false;
        }
    }
}
