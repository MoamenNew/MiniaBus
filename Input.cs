using OpenTK.Mathematics;
using OpenTK.Windowing.GraphicsLibraryFramework;

namespace MiniaBus;

/// <summary>
/// All the controls of the game (3 controls):
///   1. Play button  (mouse click on the screen)
///   2. Pause button (mouse click on the screen)
///   3. Space key    (toggle play / pause)
///
/// The buttons live on the screen in scene coordinates. Because our
/// projection has (0,0) at the top-left corner, the mouse position needs no
/// Y flip. It only has to be converted from window pixels to scene units
/// (this is done in Game.WindowToScene).
/// </summary>
public sealed class Input
{
    // Scene coordinates (the scene is 680 x 380). Both buttons are at the left.
    public static readonly Box2 PlayButton = new Box2(8f, 292f, 52f, 336f);
    public static readonly Box2 PauseButton = new Box2(60f, 292f, 104f, 336f);

    /// <summary>True while the bus is allowed to drive.</summary>
    public bool Running { get; private set; } = true;

    /// <summary>Called every frame with the keyboard state.</summary>
    public void Update(KeyboardState keyboard)
    {
        if (keyboard.IsKeyPressed(Keys.Space))
            Running = !Running;
    }

    /// <summary>Called on a left mouse click, with the position in scene units.</summary>
    public void OnClick(Vector2 scenePosition)
    {
        // the click must be INSIDE the rectangle that was drawn
        if (PlayButton.ContainsInclusive(scenePosition))
            Running = true;
        else if (PauseButton.ContainsInclusive(scenePosition))
            Running = false;
    }
}
