using OpenTK.Graphics.OpenGL4;
using OpenTK.Mathematics;

namespace ModelsViewer.Rendering;

internal sealed class ChamberView : IDisposable
{
    internal const float Scale = 4.8f / 320;
    private readonly int program, texture, transformLocation, eyeLocation, wireLocation;
    private static readonly Vector4 Background = new(.037f, .039f, .078f, 1);

    internal ChamberView(string map, Func<string, int> link)
    {
        const int size = 1024;
        var pixels = File.ReadAllBytes(map);
        if (pixels.Length != size * size * 4)
            throw new InvalidDataException("Неверный размер карты рельефа камня.");
        program = link("chamber");
        transformLocation = GL.GetUniformLocation(program, "uClip");
        wireLocation = GL.GetUniformLocation(program, "uWire");
        eyeLocation = GL.GetUniformLocation(program, "uEye");
        texture = GL.GenTexture();
        GL.ActiveTexture(TextureUnit.Texture0);
        GL.BindTexture(TextureTarget.Texture2D, texture);
        GL.TexImage2D(TextureTarget.Texture2D, 0, PixelInternalFormat.Rgba8, size, size, 0,
            PixelFormat.Rgba, PixelType.UnsignedByte, pixels);
        GL.GenerateMipmap(GenerateMipmapTarget.Texture2D);
        GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureMinFilter,
            (int)TextureMinFilter.LinearMipmapLinear);
        GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureMagFilter,
            (int)TextureMagFilter.Linear);
        GL.UseProgram(program);
        GL.Uniform1(GL.GetUniformLocation(program, "uStone"), 0);
        GL.UseProgram(0);
    }

    internal Matrix4 Draw(Matrix4 rotation, Vector3 pivot, float zoom, Vector2 pan,
        int width, int height, int vao, int index, int count, int wire, int wireCount)
    {
        // A rigid orbit keeps both the focal length and the distance to the pivot
        // independent of yaw/pitch. Only an explicit zoom or resize changes framing.
        const float distance = 14f;
        float aspect = width / (float)height;
        float halfHeight = MathF.Max(1.86f, 2.82f / aspect) / zoom;
        var view = Matrix4.CreateTranslation(-pivot) * rotation
            * Matrix4.CreateTranslation(0, 0, -distance);
        var projection = Matrix4.CreatePerspectiveFieldOfView(
            2 * MathF.Atan(halfHeight / distance), aspect, .5f, 32f);
        var clip = view * projection * Matrix4.CreateTranslation(pan.X, pan.Y, 0);
        Vector3 eye = pivot + distance * rotation.Column2.Xyz;

        GL.ClearColor(Background.X, Background.Y, Background.Z, 1);
        GL.Clear(ClearBufferMask.ColorBufferBit | ClearBufferMask.DepthBufferBit);
        GL.UseProgram(program);
        GL.UniformMatrix4(transformLocation, false, ref clip);
        GL.Uniform3(eyeLocation, ref eye);
        GL.Uniform1(wireLocation, 0);
        GL.ActiveTexture(TextureUnit.Texture0);
        GL.BindTexture(TextureTarget.Texture2D, texture);
        GL.BindVertexArray(vao);
        GL.BindBuffer(BufferTarget.ElementArrayBuffer, index);
        if (wireCount != 0)
        {
            GL.Enable(EnableCap.PolygonOffsetFill);
            GL.PolygonOffset(1, 1);
        }
        GL.Enable(EnableCap.CullFace);
        GL.DrawElements(PrimitiveType.Triangles, count, DrawElementsType.UnsignedInt, 0);
        GL.Disable(EnableCap.CullFace);
        if (wireCount != 0)
        {
            GL.Disable(EnableCap.PolygonOffsetFill);
            GL.Uniform1(wireLocation, 1);
            GL.Enable(EnableCap.Blend);
            GL.BlendFunc(BlendingFactor.SrcAlpha, BlendingFactor.OneMinusSrcAlpha);
            GL.DepthFunc(DepthFunction.Lequal);
            GL.BindBuffer(BufferTarget.ElementArrayBuffer, wire);
            GL.DrawElements(PrimitiveType.Lines, wireCount, DrawElementsType.UnsignedInt, 0);
            GL.DepthFunc(DepthFunction.Less);
            GL.Disable(EnableCap.Blend);
        }
        GL.BindVertexArray(0);
        return clip;
    }

    public void Dispose()
    {
        GL.DeleteTexture(texture);
        GL.DeleteProgram(program);
    }
}
