namespace ScourgeMod.Content.Shaders;

/// <summary>
/// Keeps physical button edges separate from the input values masked for the game.
/// A press owned by the panel stays blocked through its release frame, even after closing.
/// </summary>
internal sealed class ShaderDemoInputCapture
{
    private bool previousLeft;
    private bool previousRight;
    private bool capturedLeft;
    private bool capturedRight;

    public bool LeftDown { get; private set; }
    public bool RightDown { get; private set; }
    public bool LeftPressed { get; private set; }
    public bool RightPressed { get; private set; }
    public bool BlocksLeft { get; private set; }
    public bool BlocksRight { get; private set; }
    public bool OwnsLeft { get; private set; }
    public bool OwnsRight { get; private set; }
    public bool BlocksMouse => BlocksLeft || BlocksRight;

    /// <summary>
    /// Call once per input update with physical state, before masking game input.
    /// Pressed reports a raw edge; UI actions must also require visible and pointerInside.
    /// </summary>
    public void Update(bool visible, bool pointerInside, bool leftDown, bool rightDown)
    {
        LeftDown = leftDown;
        RightDown = rightDown;
        LeftPressed = leftDown && !previousLeft;
        RightPressed = rightDown && !previousRight;

        bool hovering = visible && pointerInside;
        if (hovering)
        {
            capturedLeft |= LeftPressed;
            capturedRight |= RightPressed;
        }

        // Compute outputs before clearing ownership so the release frame is swallowed.
        OwnsLeft = capturedLeft;
        OwnsRight = capturedRight;
        BlocksLeft = hovering || capturedLeft;
        BlocksRight = hovering || capturedRight;
        capturedLeft &= leftDown;
        capturedRight &= rightDown;
        previousLeft = leftDown;
        previousRight = rightDown;
    }

    /// <summary>
    /// On opening, swallow already held buttons until release without generating a UI press.
    /// Closing must keep this state; use Reset only when leaving the world or unloading.
    /// </summary>
    public void CaptureHeldButtons(bool leftDown, bool rightDown)
    {
        LeftDown = previousLeft = leftDown;
        RightDown = previousRight = rightDown;
        LeftPressed = false;
        RightPressed = false;
        capturedLeft |= leftDown;
        capturedRight |= rightDown;
        // Opening can occur in a release frame; keep that frame's mask intact.
        OwnsLeft |= capturedLeft;
        OwnsRight |= capturedRight;
        BlocksLeft |= capturedLeft;
        BlocksRight |= capturedRight;
    }

    public void Reset()
    {
        previousLeft = previousRight = false;
        capturedLeft = capturedRight = false;
        LeftDown = RightDown = false;
        LeftPressed = RightPressed = false;
        BlocksLeft = BlocksRight = false;
        OwnsLeft = OwnsRight = false;
    }
}
