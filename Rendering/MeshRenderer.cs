using OpenTK.Graphics.OpenGL4;
using OpenTK.Mathematics;
using System.Drawing;

namespace ModelsViewer.Rendering;

public sealed class MeshRenderer : IDisposable
{
    private ChamberView? chamber;
    private Matrix4 clipToModel;
    public Vector3 Pivot { get; set; }
    private int surfaceLocation;
    private int backgroundProgram;
    private int backgroundVao;
    private int framingLocation;
    private int shadowLocation;
    private int shaderProgram;
    private int plateTexture;
    private int modelLocation;
    private int viewLocation;
    private int projectionLocation;
    private int renderModeLocation;
    private int cameraPositionLocation;
    private int keyLightPositionLocation;
    private int plateTextureLocation;
    private int glassOpacityLocation;
    private int interiorLightIntensityLocation;
    private int viewportWidth = 1;
    private int viewportHeight = 1;
    private MeshBuffers? activeMesh;
    private bool disposed;

    public ModelDefinition? ActiveModel { get; private set; }
    public int VertexCount => activeMesh?.VertexCount ?? 0;
    public int TriangleCount => activeMesh?.TriangleCount ?? 0;

    public void Initialize()
    {
        GL.ClearColor(1f, 1f, 1f, 1f);
        GL.Enable(EnableCap.DepthTest);
        GL.Enable(EnableCap.Multisample);
        GL.Disable(EnableCap.CullFace);

        shaderProgram = Link("mesh");
        surfaceLocation = GL.GetUniformLocation(shaderProgram, "uMatte");
        backgroundProgram = Link("studio");
        backgroundVao = GL.GenVertexArray();
        framingLocation = GL.GetUniformLocation(backgroundProgram, "uFraming");
        shadowLocation = GL.GetUniformLocation(backgroundProgram, "uShadow");
        modelLocation = GL.GetUniformLocation(shaderProgram, "uModel");
        viewLocation = GL.GetUniformLocation(shaderProgram, "uView");
        projectionLocation = GL.GetUniformLocation(shaderProgram, "uProjection");
        renderModeLocation = GL.GetUniformLocation(shaderProgram, "uRenderMode");
        cameraPositionLocation = GL.GetUniformLocation(shaderProgram, "uCameraPosition");
        keyLightPositionLocation = GL.GetUniformLocation(shaderProgram, "uKeyLightPosition");
        plateTextureLocation = GL.GetUniformLocation(shaderProgram, "uPlateTexture");
        glassOpacityLocation = GL.GetUniformLocation(shaderProgram, "uGlassOpacity");
        interiorLightIntensityLocation = GL.GetUniformLocation(
            shaderProgram,
            "uInteriorLightIntensity");
        plateTexture = CreatePlateTexture();

    }

    private static int Link(string name)
    {
        int vertex = 0, fragment = 0;
        int program = GL.CreateProgram();
        try
        {
            vertex = CompileShader(ShaderType.VertexShader, LoadShaderSource(name + ".vert"));
            fragment = CompileShader(ShaderType.FragmentShader, LoadShaderSource(name + ".frag"));
            GL.AttachShader(program, vertex);
            GL.AttachShader(program, fragment);
            GL.LinkProgram(program);
            GL.GetProgram(program, GetProgramParameterName.LinkStatus, out var linked);
            if (linked == 0) throw new InvalidOperationException(GL.GetProgramInfoLog(program));
            GL.DetachShader(program, vertex);
            GL.DetachShader(program, fragment);
            return program;
        }
        catch
        {
            GL.DeleteProgram(program);
            throw;
        }
        finally
        {
            if (vertex != 0) GL.DeleteShader(vertex);
            if (fragment != 0) GL.DeleteShader(fragment);
        }
    }

    public void SelectModel(ModelDefinition model)
    {
        if (ActiveModel == model) return;
        var data = FilledObjMesh.Load(model.FilePath, model.Kind);
        if (model.Kind == ModelKind.Chamber && chamber is null)
        {
            string path = Path.Combine(Path.GetDirectoryName(model.FilePath)!, "limestone.rgba");
            chamber = new ChamberView(path, Link);
        }
        var next = UploadMesh(data);
        Pivot = Vector3.Zero;
        activeMesh?.Dispose();
        activeMesh = next;
        ActiveModel = model;
    }

    private static MeshBuffers UploadMesh(FilledMeshData mesh)
    {
        var vertexArray = GL.GenVertexArray();
        var vertexBuffer = GL.GenBuffer();
        var indexBuffer = GL.GenBuffer();
        var transparentGlassIndexBuffer = GL.GenBuffer();
        var wireIndexBuffer = GL.GenBuffer();

        GL.BindVertexArray(vertexArray);
        GL.BindBuffer(BufferTarget.ArrayBuffer, vertexBuffer);
        GL.BufferData(
            BufferTarget.ArrayBuffer,
            mesh.VertexData.Length * sizeof(float),
            mesh.VertexData,
            BufferUsageHint.StaticDraw);

        GL.BindBuffer(BufferTarget.ElementArrayBuffer, indexBuffer);
        GL.BufferData(
            BufferTarget.ElementArrayBuffer,
            mesh.Indices.Length * sizeof(uint),
            mesh.Indices,
            BufferUsageHint.StaticDraw);

        GL.BindBuffer(BufferTarget.ElementArrayBuffer, transparentGlassIndexBuffer);
        GL.BufferData(
            BufferTarget.ElementArrayBuffer,
            mesh.TransparentGlassIndices.Length * sizeof(uint),
            mesh.TransparentGlassIndices,
            BufferUsageHint.StaticDraw);

        GL.BindBuffer(BufferTarget.ElementArrayBuffer, wireIndexBuffer);
        GL.BufferData(
            BufferTarget.ElementArrayBuffer,
            mesh.WireIndices.Length * sizeof(uint),
            mesh.WireIndices,
            BufferUsageHint.StaticDraw);

        const int stride = 12 * sizeof(float);
        GL.VertexAttribPointer(0, 3, VertexAttribPointerType.Float, false, stride, 0);
        GL.EnableVertexAttribArray(0);
        GL.VertexAttribPointer(1, 3, VertexAttribPointerType.Float, false, stride, 3 * sizeof(float));
        GL.EnableVertexAttribArray(1);
        GL.VertexAttribPointer(2, 3, VertexAttribPointerType.Float, false, stride, 6 * sizeof(float));
        GL.EnableVertexAttribArray(2);
        GL.VertexAttribPointer(3, 3, VertexAttribPointerType.Float, false, stride, 9 * sizeof(float));
        GL.EnableVertexAttribArray(3);

        GL.BindVertexArray(0);
        GL.BindBuffer(BufferTarget.ArrayBuffer, 0);

        return new MeshBuffers(
            vertexArray,
            vertexBuffer,
            indexBuffer,
            transparentGlassIndexBuffer,
            wireIndexBuffer,
            mesh.Indices.Length,
            mesh.TransparentGlassIndices.Length,
            mesh.WireIndices.Length,
            mesh.VertexCount,
            mesh.TriangleCount,
            mesh.Radius);
    }

    public void Resize(int width, int height)
    {
        viewportWidth = Math.Max(1, width);
        viewportHeight = Math.Max(1, height);
        GL.Viewport(0, 0, viewportWidth, viewportHeight);
    }

    public void Render(float yawRadians, float pitchRadians, bool showWireframe, float zoom, Vector2 pan)
    {
        GL.Clear(ClearBufferMask.ColorBufferBit | ClearBufferMask.DepthBufferBit);
        if (activeMesh is null)
        {
            return;
        }

        float aspect = viewportWidth / (float)viewportHeight;
        var model = Matrix4.CreateRotationY(yawRadians) * Matrix4.CreateRotationX(pitchRadians);
        if (ActiveModel?.Kind == ModelKind.Chamber)
        {
            var transform = chamber!.Draw(model, Pivot, zoom, pan, viewportWidth, viewportHeight,
                activeMesh.VertexArray, activeMesh.IndexBuffer, activeMesh.IndexCount,
                activeMesh.WireIndexBuffer, showWireframe ? activeMesh.WireIndexCount : 0);
            clipToModel = transform.Inverted();
            return;
        }
        model = Matrix4.CreateTranslation(-Pivot) * model;
        bool prince = ActiveModel?.Kind == ModelKind.Prince;
        var cameraPosition = new Vector3(0, 0, prince ? 13f : 10f);
        var view = Matrix4.LookAt(cameraPosition, Vector3.Zero, Vector3.UnitY);
        // Fit a bounding sphere even in portrait windows. Pan in clip space to zoom about the cursor.
        float radius = activeMesh.Radius;
        float distance = cameraPosition.Z;
        float halfHeight = radius / MathF.Sqrt(distance * distance - radius * radius)
            / (0.90f * zoom * Math.Min(1, aspect));
        var projection = Matrix4.CreatePerspectiveFieldOfView(2 * MathF.Atan(halfHeight), aspect, 0.1f, 100f)
            * Matrix4.CreateTranslation(pan.X, pan.Y, 0);
        clipToModel = (model * view * projection).Inverted();
        var keyLightPosition = new Vector3(-5.4f, 7.4f, 5.4f);

        GL.Disable(EnableCap.DepthTest);
        GL.UseProgram(backgroundProgram);
        GL.Uniform4(framingLocation, pan.X, pan.Y, halfHeight * aspect, halfHeight);
        GL.Uniform2(shadowLocation, prince ? pitchRadians : -2f, distance);
        GL.BindVertexArray(backgroundVao);
        GL.DrawArrays(PrimitiveType.Triangles, 0, 3);
        GL.Enable(EnableCap.DepthTest);

        GL.UseProgram(shaderProgram);
        GL.Uniform1(surfaceLocation, ActiveModel?.Kind is ModelKind.Karoq or ModelKind.Mazda6 ? 0 : 1);
        GL.UniformMatrix4(modelLocation, false, ref model);
        GL.UniformMatrix4(viewLocation, false, ref view);
        GL.UniformMatrix4(projectionLocation, false, ref projection);
        GL.Uniform3(cameraPositionLocation, ref cameraPosition);
        GL.Uniform3(keyLightPositionLocation, ref keyLightPosition);
        GL.ActiveTexture(TextureUnit.Texture0);
        GL.BindTexture(TextureTarget.Texture2D, plateTexture);
        GL.Uniform1(plateTextureLocation, 0);
        GL.Uniform1(
            glassOpacityLocation,
            activeMesh.TransparentGlassIndexCount > 0 ? 0.14f : 1f);
        GL.Uniform1(
            interiorLightIntensityLocation,
            ActiveModel?.Kind == ModelKind.Mazda6 ? 0.26f : 0f);
        GL.BindVertexArray(activeMesh.VertexArray);

        GL.Enable(EnableCap.PolygonOffsetFill);
        GL.PolygonOffset(1f, 1f);
        GL.BindBuffer(BufferTarget.ElementArrayBuffer, activeMesh.IndexBuffer);
        GL.Uniform1(renderModeLocation, 0);
        GL.DrawElements(
            PrimitiveType.Triangles,
            activeMesh.IndexCount,
            DrawElementsType.UnsignedInt,
            0);
        GL.Disable(EnableCap.PolygonOffsetFill);

        if (activeMesh.TransparentGlassIndexCount > 0)
        {
            GL.Enable(EnableCap.Blend);
            GL.BlendFunc(BlendingFactor.SrcAlpha, BlendingFactor.OneMinusSrcAlpha);
            GL.DepthMask(false);
            GL.DepthFunc(DepthFunction.Lequal);
            GL.BindBuffer(
                BufferTarget.ElementArrayBuffer,
                activeMesh.TransparentGlassIndexBuffer);
            GL.Uniform1(renderModeLocation, 2);
            GL.DrawElements(
                PrimitiveType.Triangles,
                activeMesh.TransparentGlassIndexCount,
                DrawElementsType.UnsignedInt,
                0);
            GL.DepthMask(true);
            GL.DepthFunc(DepthFunction.Less);
            GL.Disable(EnableCap.Blend);
        }

        if (showWireframe)
        {
            GL.Enable(EnableCap.Blend);
            GL.BlendFunc(BlendingFactor.SrcAlpha, BlendingFactor.OneMinusSrcAlpha);
            GL.DepthFunc(DepthFunction.Lequal);
            GL.LineWidth(1f);
            GL.BindBuffer(BufferTarget.ElementArrayBuffer, activeMesh.WireIndexBuffer);
            GL.Uniform1(renderModeLocation, 1);
            GL.DrawElements(
                PrimitiveType.Lines,
                activeMesh.WireIndexCount,
                DrawElementsType.UnsignedInt,
                0);
            GL.DepthFunc(DepthFunction.Less);
            GL.Disable(EnableCap.Blend);
        }

        GL.BindVertexArray(0);
    }

    public bool FocusAt(Point pixel, float yaw, float pitch, bool wireframe, float zoom, Vector2 pan)
    {
        if (activeMesh is null || pixel.X < 0 || pixel.Y < 0 ||
            pixel.X >= viewportWidth || pixel.Y >= viewportHeight) return false;

        // Read a fresh back buffer before swapping. Use its actual projection, including zoom and pan.
        Render(yaw, pitch, wireframe, zoom, pan);
        int y = viewportHeight - pixel.Y - 1;
        float depth = 1;
        GL.ReadPixels(pixel.X, y, 1, 1, OpenTK.Graphics.OpenGL4.PixelFormat.DepthComponent,
            PixelType.Float, ref depth);
        if (depth >= 1 || !float.IsFinite(depth)) return false;
        var hit = new Vector4((pixel.X + .5f) * 2 / viewportWidth - 1,
            (y + .5f) * 2 / viewportHeight - 1, depth * 2 - 1, 1) * clipToModel;
        if (MathF.Abs(hit.W) < 1e-6f) return false;
        Pivot = hit.Xyz / hit.W;
        return true;
    }

    public void Dispose()
    {
        if (disposed)
        {
            return;
        }

        activeMesh?.Dispose();
        GL.DeleteVertexArray(backgroundVao);
        GL.DeleteProgram(backgroundProgram);
        activeMesh = null;
        chamber?.Dispose();

        if (plateTexture != 0)
        {
            GL.DeleteTexture(plateTexture);
        }

        if (shaderProgram != 0)
        {
            GL.DeleteProgram(shaderProgram);
        }

        disposed = true;
    }

    private static int CreatePlateTexture()
    {
        const int width = 512;
        const int height = 128;
        using var bitmap = new Bitmap(
            width,
            height,
            System.Drawing.Imaging.PixelFormat.Format32bppArgb);
        using (var graphics = Graphics.FromImage(bitmap))
        using (var font = new Font("Arial", 82f, FontStyle.Bold, GraphicsUnit.Pixel))
        using (var brush = new SolidBrush(Color.Black))
        using (var format = new StringFormat
        {
            Alignment = StringAlignment.Center,
            LineAlignment = StringAlignment.Center,
            FormatFlags = StringFormatFlags.NoWrap,
        })
        {
            graphics.Clear(Color.White);
            graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
            graphics.DrawString(
                "\u041D\u0410\u0422\u0410\u0428\u0410",
                font,
                brush,
                new RectangleF(0f, -4f, width, height),
                format);
        }

        bitmap.RotateFlip(RotateFlipType.RotateNoneFlipY);
        var bitmapData = bitmap.LockBits(
            new Rectangle(0, 0, width, height),
            System.Drawing.Imaging.ImageLockMode.ReadOnly,
            System.Drawing.Imaging.PixelFormat.Format32bppArgb);

        var texture = GL.GenTexture();
        GL.BindTexture(TextureTarget.Texture2D, texture);
        try
        {
            GL.TexImage2D(
                TextureTarget.Texture2D,
                0,
                PixelInternalFormat.Rgba,
                width,
                height,
                0,
                OpenTK.Graphics.OpenGL4.PixelFormat.Bgra,
                PixelType.UnsignedByte,
                bitmapData.Scan0);
        }
        finally
        {
            bitmap.UnlockBits(bitmapData);
        }

        GL.GenerateMipmap(GenerateMipmapTarget.Texture2D);
        GL.TexParameter(
            TextureTarget.Texture2D,
            TextureParameterName.TextureMinFilter,
            (int)TextureMinFilter.LinearMipmapLinear);
        GL.TexParameter(
            TextureTarget.Texture2D,
            TextureParameterName.TextureMagFilter,
            (int)TextureMagFilter.Linear);
        GL.TexParameter(
            TextureTarget.Texture2D,
            TextureParameterName.TextureWrapS,
            (int)TextureWrapMode.ClampToEdge);
        GL.TexParameter(
            TextureTarget.Texture2D,
            TextureParameterName.TextureWrapT,
            (int)TextureWrapMode.ClampToEdge);
        GL.BindTexture(TextureTarget.Texture2D, 0);
        return texture;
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

    private sealed record MeshBuffers(
        int VertexArray,
        int VertexBuffer,
        int IndexBuffer,
        int TransparentGlassIndexBuffer,
        int WireIndexBuffer,
        int IndexCount,
        int TransparentGlassIndexCount,
        int WireIndexCount,
        int VertexCount,
        int TriangleCount,
        float Radius) : IDisposable
    {
        public void Dispose()
        {
            GL.DeleteBuffer(IndexBuffer);
            GL.DeleteBuffer(TransparentGlassIndexBuffer);
            GL.DeleteBuffer(WireIndexBuffer);
            GL.DeleteBuffer(VertexBuffer);
            GL.DeleteVertexArray(VertexArray);
        }
    }
}
