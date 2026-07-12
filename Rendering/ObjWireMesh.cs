using System.Globalization;
using OpenTK.Mathematics;

namespace WinFormsOpenGLCube.Rendering;

internal static class ObjWireMesh
{
    public static float[] LoadWireVertices(string path)
    {
        var positions = new List<Vector3>();
        var edges = new HashSet<Edge>();

        foreach (var rawLine in File.ReadLines(path))
        {
            var line = rawLine.Trim();

            if (line.Length == 0 || line.StartsWith("#", StringComparison.Ordinal))
            {
                continue;
            }

            if (line.StartsWith("v ", StringComparison.Ordinal))
            {
                positions.Add(ParseVertex(line));
                continue;
            }

            if (line.StartsWith("f ", StringComparison.Ordinal))
            {
                AddFaceEdges(line, positions.Count, edges);
            }
        }

        if (positions.Count == 0 || edges.Count == 0)
        {
            throw new InvalidOperationException($"OBJ model does not contain usable wire geometry: {path}");
        }

        NormalizePositions(positions);

        var vertices = new List<float>(edges.Count * 12);
        foreach (var edge in edges)
        {
            AddLineVertex(vertices, positions[edge.A]);
            AddLineVertex(vertices, positions[edge.B]);
        }

        return vertices.ToArray();
    }

    private static Vector3 ParseVertex(string line)
    {
        var parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length < 4)
        {
            throw new InvalidOperationException($"Invalid OBJ vertex line: {line}");
        }

        return new Vector3(
            ParseFloat(parts[1]),
            ParseFloat(parts[2]),
            ParseFloat(parts[3]));
    }

    private static void AddFaceEdges(string line, int vertexCount, HashSet<Edge> edges)
    {
        var parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length < 4)
        {
            return;
        }

        var face = new List<int>(parts.Length - 1);
        for (var i = 1; i < parts.Length; i++)
        {
            face.Add(ParseFaceVertexIndex(parts[i], vertexCount));
        }

        for (var i = 0; i < face.Count; i++)
        {
            var a = face[i];
            var b = face[(i + 1) % face.Count];
            if (a != b)
            {
                edges.Add(new Edge(a, b));
            }
        }
    }

    private static int ParseFaceVertexIndex(string token, int vertexCount)
    {
        var vertexToken = token.Split('/')[0];
        var objIndex = int.Parse(vertexToken, CultureInfo.InvariantCulture);
        var zeroBased = objIndex > 0 ? objIndex - 1 : vertexCount + objIndex;

        if (zeroBased < 0 || zeroBased >= vertexCount)
        {
            throw new InvalidOperationException($"OBJ face references invalid vertex index: {token}");
        }

        return zeroBased;
    }

    private static float ParseFloat(string value)
    {
        return float.Parse(value, CultureInfo.InvariantCulture);
    }

    private static void NormalizePositions(List<Vector3> positions)
    {
        var min = positions[0];
        var max = positions[0];

        foreach (var position in positions)
        {
            min = Vector3.ComponentMin(min, position);
            max = Vector3.ComponentMax(max, position);
        }

        var center = (min + max) * 0.5f;
        var size = max - min;
        var scale = 2.8f / MathF.Max(size.X, MathF.Max(size.Y, size.Z));

        for (var i = 0; i < positions.Count; i++)
        {
            var p = (positions[i] - center) * scale;
            positions[i] = new Vector3(p.X, p.Y, -p.Z);
        }
    }

    private static void AddLineVertex(List<float> vertices, Vector3 position)
    {
        vertices.Add(position.X);
        vertices.Add(position.Y);
        vertices.Add(position.Z);
        vertices.Add(0f);
        vertices.Add(0f);
        vertices.Add(0f);
    }

    private readonly record struct Edge
    {
        public Edge(int a, int b)
        {
            if (a < b)
            {
                A = a;
                B = b;
            }
            else
            {
                A = b;
                B = a;
            }
        }

        public int A { get; }
        public int B { get; }
    }
}
