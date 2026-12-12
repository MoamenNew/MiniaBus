namespace MiniaBus;

/// <summary>
/// Entry point. Creates the window and starts the game loop.
/// </summary>
public static class Program
{
    public static void Main()
    {
        using var game = new Game();
        game.Run();
    }
}
