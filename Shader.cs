using OpenTK.Graphics.OpenGL4;
using OpenTK.Mathematics;

namespace MiniaBus;

/// <summary>
/// The GLSL source code of the single shader program used by the whole project.
///
/// Every vertex carries TWO colors (day and night) and a "kind" number.
/// The vertex shader mixes the two colors using a value that comes from the
/// day/night cycle, so the whole scene changes color without rebuilding any
/// vertex data. The mixed color is passed to the fragment shader.
///
/// The position is transformed by the matrix  uProj * uModel  (this is where
/// Translation, Rotation, Scaling, Shearing and Reflection are applied).
/// </summary>
public static class ShaderSources
{
    public const string Vertex = @"
#version 330 core

layout(location = 0) in vec2  aPos;
layout(location = 1) in vec4  aDay;     // color during the day
layout(location = 2) in vec4  aNight;   // color during the night
layout(location = 3) in float aKind;    // which cycle value controls the mix

uniform mat4  uProj;        // orthographic projection (scene units -> screen)
uniform mat4  uModel;       // transformation matrix of the current object
uniform float uNight;       // 0 = day ... 1 = night
uniform float uLamp;        // lamps and lit windows turn on a bit later
uniform float uStars;       // stars appear in the deep night
uniform float uPointSize;   // size of GL_POINTS (star twinkle)
uniform float uAlpha;       // extra transparency (used for the buttons)
uniform vec4  uSkyTop;      // sky colors are computed on the CPU
uniform vec4  uSkyBot;
uniform vec4  uSun;

out vec4 vColor;            // goes to the fragment shader

void main()
{
    gl_Position  = uProj * uModel * vec4(aPos, 0.0, 1.0);
    gl_PointSize = uPointSize;

    int kind = int(aKind + 0.5);
    vec4 c;
    if      (kind == 0) c = mix(aDay, aNight, uNight);
    else if (kind == 1) c = mix(aDay, aNight, uLamp);
    else if (kind == 2) c = mix(aDay, aNight, uStars);
    else if (kind == 3) c = uSkyTop;
    else if (kind == 4) c = uSkyBot;
    else                c = uSun;

    c.a *= uAlpha;
    vColor = c;
}";

    public const string Fragment = @"
#version 330 core

in  vec4 vColor;            // interpolated vertex color
out vec4 FragColor;

void main()
{
    FragColor = vColor;
}";
}

/// <summary>
/// Compiles, links and uses a GLSL program, and sets its uniforms.
/// </summary>
public sealed class Shader : IDisposable
{
    private readonly int _program;
    private readonly Dictionary<string, int> _locations = new();

    public Shader(string vertexSource, string fragmentSource)
    {
        int vs = Compile(ShaderType.VertexShader, vertexSource);
        int fs = Compile(ShaderType.FragmentShader, fragmentSource);

        _program = GL.CreateProgram();
        GL.AttachShader(_program, vs);
        GL.AttachShader(_program, fs);
        GL.LinkProgram(_program);

        GL.GetProgram(_program, GetProgramParameterName.LinkStatus, out int ok);
        if (ok == 0)
            throw new Exception("Shader link error:\n" + GL.GetProgramInfoLog(_program));

        GL.DetachShader(_program, vs);
        GL.DetachShader(_program, fs);
        GL.DeleteShader(vs);
        GL.DeleteShader(fs);
    }

    private static int Compile(ShaderType type, string source)
    {
        int shader = GL.CreateShader(type);
        GL.ShaderSource(shader, source.TrimStart());   // "#version" must come first
        GL.CompileShader(shader);

        GL.GetShader(shader, ShaderParameter.CompileStatus, out int ok);
        if (ok == 0)
            throw new Exception($"{type} compile error:\n{GL.GetShaderInfoLog(shader)}");

        return shader;
    }

    public void Use() => GL.UseProgram(_program);

    // Uniform locations are cached because asking OpenGL every frame is slow.
    private int Location(string name)
    {
        if (!_locations.TryGetValue(name, out int loc))
        {
            loc = GL.GetUniformLocation(_program, name);
            _locations[name] = loc;
        }
        return loc;
    }

    public void SetFloat(string name, float value) => GL.Uniform1(Location(name), value);

    public void SetVector4(string name, Vector4 v) =>
        GL.Uniform4(Location(name), v.X, v.Y, v.Z, v.W);

    // OpenTK matrices are row-major. With transpose = false OpenGL reads them
    // as column-major, which is exactly what "uProj * uModel * vec4" needs.
    public void SetMatrix4(string name, Matrix4 matrix) =>
        GL.UniformMatrix4(Location(name), false, ref matrix);

    public void Dispose() => GL.DeleteProgram(_program);
}
