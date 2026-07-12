using OpenTK.Graphics.OpenGL4;
using OpenTK.Mathematics;
using System.Drawing;
using System.Runtime;
using System.Runtime.CompilerServices;

namespace WinFormsOpenGLCube.Rendering;

public sealed class CarMeshRenderer : IDisposable
{
    private static readonly Vector3 CameraPosition = new(-6.4f, 2.75f, 6.8f);
    private static readonly Vector3 CameraTarget = new(0f, 0f, 0f);
    private static readonly Vector3 KeyLightPosition = new(-7.2f, 7.4f, 3.8f);

    private readonly Dictionary<VehicleKind, MeshBuffers> meshes = new();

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

    public VehicleKind ActiveVehicle { get; private set; } = VehicleKind.Karoq;
    public int VertexCount => activeMesh?.VertexCount ?? 0;
    public int TriangleCount => activeMesh?.TriangleCount ?? 0;
    public string VehicleName => GetDefinition(ActiveVehicle).Name;
    public string VehicleDescription => GetDefinition(ActiveVehicle).Description;

    public void Initialize()
    {
        GL.ClearColor(1f, 1f, 1f, 1f);
        GL.Enable(EnableCap.DepthTest);
        GL.Enable(EnableCap.Multisample);
        GL.Disable(EnableCap.CullFace);

        var vertexShader = CompileShader(ShaderType.VertexShader, LoadShaderSource("mesh.vert"));
        var fragmentShader = CompileShader(ShaderType.FragmentShader, LoadShaderSource("mesh.frag"));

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
            throw new InvalidOperationException($"Mesh shader program link failed:{Environment.NewLine}{log}");
        }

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

        SelectVehicle(VehicleKind.Karoq);
    }

    public void SelectVehicle(VehicleKind vehicle)
    {
        if (activeMesh is not null && ActiveVehicle == vehicle)
        {
            return;
        }

        if (!meshes.TryGetValue(vehicle, out var mesh))
        {
            var definition = GetDefinition(vehicle);
            mesh = LoadAndUploadMesh(definition);
            meshes.Add(vehicle, mesh);

            // OBJ parsing creates large one-shot arrays that are no longer needed after upload.
            GCSettings.LargeObjectHeapCompactionMode =
                GCLargeObjectHeapCompactionMode.CompactOnce;
            GC.Collect(GC.MaxGeneration, GCCollectionMode.Forced, true, true);
        }

        activeMesh = mesh;
        ActiveVehicle = vehicle;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static MeshBuffers LoadAndUploadMesh(VehicleDefinition definition)
    {
        var data = FilledObjMesh.Load(
            Path.Combine(AppContext.BaseDirectory, "Models", definition.FileName));
        return UploadMesh(data);
    }

    private static VehicleDefinition GetDefinition(VehicleKind vehicle)
    {
        return vehicle switch
        {
            VehicleKind.Karoq => new VehicleDefinition(
                "Skoda Karoq 2018",
                "Купленная OBJ-модель",
                "skoda_karoq_2018.obj"),
            VehicleKind.Mazda6 => new VehicleDefinition(
                "Mazda 6",
                "Купленная детальная OBJ-модель",
                "mazda_6.obj"),
            _ => throw new ArgumentOutOfRangeException(nameof(vehicle), vehicle, null),
        };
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
            mesh.TriangleCount);
    }

    public void Resize(int width, int height)
    {
        viewportWidth = Math.Max(1, width);
        viewportHeight = Math.Max(1, height);
        GL.Viewport(0, 0, viewportWidth, viewportHeight);
    }

    public void Render(float yawRadians, float pitchRadians, bool showWireframe)
    {
        GL.Clear(ClearBufferMask.ColorBufferBit | ClearBufferMask.DepthBufferBit);
        if (activeMesh is null)
        {
            return;
        }

        var aspectRatio = viewportWidth / (float)viewportHeight;
        var model = Matrix4.CreateRotationX(pitchRadians) * Matrix4.CreateRotationY(yawRadians);
        var view = Matrix4.LookAt(CameraPosition, CameraTarget, Vector3.UnitY);
        var projection = Matrix4.CreatePerspectiveFieldOfView(
            MathHelper.DegreesToRadians(35f),
            aspectRatio,
            0.1f,
            100f);
        var cameraPosition = CameraPosition;
        var keyLightPosition = KeyLightPosition;

        GL.UseProgram(shaderProgram);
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
            ActiveVehicle == VehicleKind.Mazda6 ? 0.26f : 0f);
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

    public void Dispose()
    {
        if (disposed)
        {
            return;
        }

        foreach (var mesh in meshes.Values)
        {
            GL.DeleteBuffer(mesh.IndexBuffer);
            GL.DeleteBuffer(mesh.TransparentGlassIndexBuffer);
            GL.DeleteBuffer(mesh.WireIndexBuffer);
            GL.DeleteBuffer(mesh.VertexBuffer);
            GL.DeleteVertexArray(mesh.VertexArray);
        }
        meshes.Clear();
        activeMesh = null;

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

    private sealed record VehicleDefinition(string Name, string Description, string FileName);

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
        int TriangleCount);
}
