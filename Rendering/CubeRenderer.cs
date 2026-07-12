using OpenTK.Graphics.OpenGL4;
using OpenTK.Mathematics;

namespace WinFormsOpenGLCube.Rendering;

public sealed class CubeRenderer : IDisposable
{
    private int shaderProgram;
    private int gridVertexArray;
    private int gridVertexBuffer;
    private int gridVertexCount;
    private int modelLocation;
    private int viewLocation;
    private int projectionLocation;
    private int viewportWidth = 1;
    private int viewportHeight = 1;
    private bool disposed;

    public void Initialize()
    {
        GL.ClearColor(1f, 1f, 1f, 1f);
        GL.Enable(EnableCap.DepthTest);

        var vertexShader = CompileShader(ShaderType.VertexShader, LoadShaderSource("cube.vert"));
        var fragmentShader = CompileShader(ShaderType.FragmentShader, LoadShaderSource("cube.frag"));

        shaderProgram = GL.CreateProgram();
        GL.AttachShader(shaderProgram, vertexShader);
        GL.AttachShader(shaderProgram, fragmentShader);
        GL.LinkProgram(shaderProgram);
        GL.GetProgram(shaderProgram, GetProgramParameterName.LinkStatus, out var linkStatus);

        GL.DetachShader(shaderProgram, vertexShader);
        GL.DetachShader(shaderProgram, fragmentShader);
        GL.DeleteShader(vertexShader);
        GL.DeleteShader(fragmentShader);

        if (linkStatus == 0)
        {
            var log = GL.GetProgramInfoLog(shaderProgram);
            throw new InvalidOperationException($"Shader program link failed:{Environment.NewLine}{log}");
        }

        modelLocation = GL.GetUniformLocation(shaderProgram, "uModel");
        viewLocation = GL.GetUniformLocation(shaderProgram, "uView");
        projectionLocation = GL.GetUniformLocation(shaderProgram, "uProjection");

        const int stride = 6 * sizeof(float);
        var gridVertices = ObjWireMesh.LoadWireVertices(Path.Combine(AppContext.BaseDirectory, "Models", "suzanne.obj"));
        gridVertexCount = gridVertices.Length / 6;
        gridVertexArray = GL.GenVertexArray();
        gridVertexBuffer = GL.GenBuffer();

        GL.BindVertexArray(gridVertexArray);
        GL.BindBuffer(BufferTarget.ArrayBuffer, gridVertexBuffer);
        GL.BufferData(BufferTarget.ArrayBuffer, gridVertices.Length * sizeof(float), gridVertices, BufferUsageHint.StaticDraw);

        GL.VertexAttribPointer(0, 3, VertexAttribPointerType.Float, false, stride, 0);
        GL.EnableVertexAttribArray(0);

        GL.VertexAttribPointer(1, 3, VertexAttribPointerType.Float, false, stride, 3 * sizeof(float));
        GL.EnableVertexAttribArray(1);

        GL.BindBuffer(BufferTarget.ArrayBuffer, 0);
        GL.BindVertexArray(0);
    }

    public void Resize(int width, int height)
    {
        viewportWidth = Math.Max(1, width);
        viewportHeight = Math.Max(1, height);
        GL.Viewport(0, 0, viewportWidth, viewportHeight);
    }

    public void Render(float yawRadians, float pitchRadians)
    {
        GL.Clear(ClearBufferMask.ColorBufferBit | ClearBufferMask.DepthBufferBit);

        var aspectRatio = viewportWidth / (float)viewportHeight;
        var model =
            Matrix4.CreateRotationX(pitchRadians) *
            Matrix4.CreateRotationY(yawRadians);
        var view = Matrix4.LookAt(new Vector3(0f, 0f, 5f), Vector3.Zero, Vector3.UnitY);
        var projection = Matrix4.CreatePerspectiveFieldOfView(MathHelper.DegreesToRadians(45f), aspectRatio, 0.1f, 100f);

        GL.UseProgram(shaderProgram);
        GL.UniformMatrix4(modelLocation, false, ref model);
        GL.UniformMatrix4(viewLocation, false, ref view);
        GL.UniformMatrix4(projectionLocation, false, ref projection);

        GL.Disable(EnableCap.DepthTest);
        GL.LineWidth(2f);
        GL.BindVertexArray(gridVertexArray);
        GL.DrawArrays(PrimitiveType.Lines, 0, gridVertexCount);
        GL.BindVertexArray(0);
        GL.Enable(EnableCap.DepthTest);
    }

    public void Dispose()
    {
        if (disposed)
        {
            return;
        }

        if (gridVertexBuffer != 0)
        {
            GL.DeleteBuffer(gridVertexBuffer);
        }

        if (gridVertexArray != 0)
        {
            GL.DeleteVertexArray(gridVertexArray);
        }

        if (shaderProgram != 0)
        {
            GL.DeleteProgram(shaderProgram);
        }

        disposed = true;
    }

    private static int CompileShader(ShaderType type, string source)
    {
        var shader = GL.CreateShader(type);
        GL.ShaderSource(shader, source);
        GL.CompileShader(shader);
        GL.GetShader(shader, ShaderParameter.CompileStatus, out var status);

        if (status != 0)
        {
            return shader;
        }

        var log = GL.GetShaderInfoLog(shader);
        GL.DeleteShader(shader);
        throw new InvalidOperationException($"{type} compilation failed:{Environment.NewLine}{log}");
    }

    private static string LoadShaderSource(string fileName)
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Shaders", fileName);
        return File.ReadAllText(path);
    }
}
