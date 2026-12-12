using OpenTK.Graphics.OpenGL4;
using OpenTK.Mathematics;
using OpenTK.Windowing.Common;
using OpenTK.Windowing.Desktop;
using OpenTK.Windowing.GraphicsLibraryFramework;

namespace MiniaBus;

/// <summary>
/// The window and the main loop.
///   OnLoad        : create the shader and the scene
///   OnUpdateFrame : read input, move the world (uses deltaTime)
///   OnRenderFrame : draw the scene
/// </summary>
public sealed class Game : GameWindow
{
    private Shader _shader = null!;
    private Scene _scene = null!;
    private readonly Input _input = new Input();

    // Orthographic projection: (0,0) is the TOP-LEFT corner and Y grows
    // downward, exactly like screen / SVG coordinates. The scene is 680 x 380.
    private static readonly Matrix4 Projection =
        Matrix4.CreateOrthographicOffCenter(0f, Scene.W, Scene.H, 0f, -1f, 1f);

    private string _lastStage = "";

    public Game()
        : base(GameWindowSettings.Default, new NativeWindowSettings
        {
            ClientSize = new Vector2i(1020, 570),       // same aspect ratio as the scene
            Title = "Minia University Bus - IT381",
            APIVersion = new Version(3, 3),
            Profile = ContextProfile.Core,
            Flags = ContextFlags.ForwardCompatible,
        })
    {
    }

    protected override void OnLoad()
    {
        base.OnLoad();

        GL.ClearColor(0f, 0f, 0f, 1f);                  // black bars if the window is stretched
        GL.Enable(EnableCap.Blend);                     // transparency (beams, glow, clouds)
        GL.BlendFunc(BlendingFactor.SrcAlpha, BlendingFactor.OneMinusSrcAlpha);
        GL.Enable(EnableCap.ProgramPointSize);          // lets the shader set the star size

        _shader = new Shader(ShaderSources.Vertex, ShaderSources.Fragment);
        _scene = new Scene();
    }

    protected override void OnUpdateFrame(FrameEventArgs args)
    {
        base.OnUpdateFrame(args);

        if (KeyboardState.IsKeyPressed(Keys.Escape))
            Close();

        _input.Update(KeyboardState);

        // deltaTime = seconds since the last frame, so the speed does not
        // depend on the frame rate.
        // (limited to 0.05 s so one slow frame can never make the State Machine jump)
        _scene.Update(MathF.Min((float)args.Time, 0.05f), _input);

        // show the time of day and the stage of the journey in the window title
        if (_scene.Status != _lastStage)
        {
            _lastStage = _scene.Status;
            Title = "Minia University Bus - IT381  |  " + _lastStage;
        }
    }

    protected override void OnRenderFrame(FrameEventArgs args)
    {
        base.OnRenderFrame(args);

        Vector2i fb = FramebufferSize;
        var (vx, vy, vw, vh, _) = Layout();

        // clear the whole window, then draw only inside the letterbox area
        GL.Viewport(0, 0, fb.X, fb.Y);
        GL.Clear(ClearBufferMask.ColorBufferBit);
        GL.Viewport(vx, vy, vw, vh);

        _shader.Use();
        _shader.SetMatrix4("uProj", Projection);
        _scene.Draw(_shader, _input);

        SwapBuffers();
    }

    protected override void OnMouseDown(MouseButtonEventArgs e)
    {
        base.OnMouseDown(e);

        if (e.Button == MouseButton.Left)
            _input.OnClick(WindowToScene(MousePosition));
    }

    protected override void OnUnload()
    {
        _shader.Dispose();
        base.OnUnload();
    }

    // ------------------------------------------------------------- helpers

    /// <summary>
    /// Keeps the 680:380 aspect ratio. Returns the viewport rectangle
    /// (in framebuffer pixels) and the pixels-per-scene-unit scale.
    /// </summary>
    private (int x, int y, int w, int h, float scale) Layout()
    {
        Vector2i fb = FramebufferSize;
        float scale = MathF.Min(fb.X / Scene.W, fb.Y / Scene.H);
        int w = (int)(Scene.W * scale);
        int h = (int)(Scene.H * scale);
        return ((fb.X - w) / 2, (fb.Y - h) / 2, w, h, scale);
    }

    /// <summary>
    /// Converts a mouse position (window coordinates, origin at the top-left)
    /// to scene units. The mouse Y already grows downward like our scene,
    /// so only the scale and the letterbox offset are needed.
    /// </summary>
    private Vector2 WindowToScene(Vector2 mouse)
    {
        float ratio = FramebufferSize.X / (float)ClientSize.X;   // handles high-DPI screens
        Vector2 px = mouse * ratio;

        var (vx, vy, _, _, scale) = Layout();
        return new Vector2((px.X - vx) / scale, (px.Y - vy) / scale);
    }
}
