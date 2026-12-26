using System.Globalization;
using OpenTK.Mathematics;

namespace ModelsViewer.Rendering;

internal sealed record FilledMeshData(
    float[] VertexData,
    uint[] Indices,
    uint[] TransparentGlassIndices,
    uint[] WireIndices,
    int VertexCount,
    int TriangleCount,
    float Radius);

internal static class FilledObjMesh
{
    public static FilledMeshData Load(string path, ModelKind kind = ModelKind.Generic)
    {
        var sourcePositions = new List<Vector3>();
        var sourceColors = new List<Vector3>();
        var sourceNormals = new List<Vector3>();
        var materials = new List<byte>();
        var sourcePlateVertices = new List<bool>();

        var positions = new List<Vector3>();
        var colors = new List<Vector3>();
        var explicitNormals = new List<Vector3?>();
        var plateVertices = new List<bool>();
        var triangles = new List<int>();
        var vertices = new Dictionary<ObjVertex, int>();
        var currentObject = string.Empty;

        foreach (var rawLine in File.ReadLines(path))
        {
            int comment = rawLine.IndexOf('#');
            var line = (comment < 0 ? rawLine : rawLine[..comment]).Replace('\t', ' ').Trim();
            if (line.Length == 0 || line.StartsWith("#", StringComparison.Ordinal))
            {
                continue;
            }

            if (line.StartsWith("o ", StringComparison.Ordinal))
            {
                currentObject = line[2..].Trim();
            }
            else if (line.StartsWith("v ", StringComparison.Ordinal))
            {
                if (kind == ModelKind.Chamber)
                {
                    materials.Add(currentObject switch
                    {
                        "rear" => 1, "slab" => 2, "iron" => 3, "wood" => 4,
                        "fire" => 5, "figure" => 6, _ => 0
                    });
                }
                ParseVertex(
                    line,
                    sourcePositions,
                    sourceColors,
                    sourcePlateVertices,
                    kind == ModelKind.Karoq && string.Equals(currentObject, "plate", StringComparison.Ordinal));
            }
            else if (line.StartsWith("vn ", StringComparison.Ordinal))
            {
                ParseNormal(line, sourceNormals);
            }
            else if (line.StartsWith("f ", StringComparison.Ordinal))
            {
                ParseFace(
                    line,
                    sourcePositions,
                    sourceColors,
                    sourceNormals,
                    sourcePlateVertices,
                    positions,
                    colors,
                    explicitNormals,
                    plateVertices,
                    vertices,
                    triangles);
            }
        }

        if (positions.Count == 0 || triangles.Count == 0)
        {
            throw new InvalidOperationException($"OBJ model has no usable filled geometry: {path}");
        }

        if (kind == ModelKind.Chamber)
        {
            // Center the orbit halfway between the near edge and the back of the wall.
            for (int i = 0; i < positions.Count; i++)
                positions[i] = (positions[i] - new Vector3(160, 95, -32)) * ChamberView.Scale;
        }
        else NormalizePositions(positions);
        var calculatedNormals = CalculateNormals(positions, triangles);
        var normals = MergeNormals(explicitNormals, calculatedNormals);
        var plateData = BuildPlateData(positions, plateVertices);
        if (kind == ModelKind.Chamber)
        {
            foreach (var (vertex, index) in vertices)
                plateData[index].X = materials[vertex.PositionIndex];
        }
        var vertexData = BuildVertexData(positions, normals, colors, plateData);
        var (indices, transparentGlassIndices) = SplitTransparentGlassIndices(
            triangles,
            colors, kind == ModelKind.Mazda6);
        var wireIndices = BuildWireIndices(triangles, positions.Count);

        return new FilledMeshData(
            vertexData,
            indices,
            transparentGlassIndices,
            wireIndices,
            positions.Count,
            triangles.Count / 3,
            MathF.Max(0.001f, positions.Max(v => v.Length)));
    }

    private static void ParseVertex(
        string line,
        List<Vector3> positions,
        List<Vector3> colors,
        List<bool> plateVertices,
        bool isPlate)
    {
        var parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length < 4)
        {
            throw new InvalidOperationException($"Invalid OBJ vertex line: {line}");
        }

        positions.Add(new Vector3(ParseFloat(parts[1]), ParseFloat(parts[2]), ParseFloat(parts[3])));
        var color = parts.Length >= 7
            ? new Vector3(ParseFloat(parts[4]), ParseFloat(parts[5]), ParseFloat(parts[6]))
            : new Vector3(0.72f, 0.72f, 0.72f);
        colors.Add(Vector3.Clamp(color, Vector3.Zero, Vector3.One));
        plateVertices.Add(isPlate);
    }

    private static void ParseNormal(string line, List<Vector3> normals)
    {
        var parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length < 4)
        {
            throw new InvalidOperationException($"Invalid OBJ normal line: {line}");
        }

        var normal = new Vector3(ParseFloat(parts[1]), ParseFloat(parts[2]), ParseFloat(parts[3]));
        normals.Add(normal.LengthSquared > 1e-10f ? Vector3.Normalize(normal) : Vector3.Zero);
    }

    private static void ParseFace(
        string line,
        IReadOnlyList<Vector3> sourcePositions,
        IReadOnlyList<Vector3> sourceColors,
        IReadOnlyList<Vector3> sourceNormals,
        IReadOnlyList<bool> sourcePlateVertices,
        List<Vector3> positions,
        List<Vector3> colors,
        List<Vector3?> explicitNormals,
        List<bool> plateVertices,
        Dictionary<ObjVertex, int> vertices,
        List<int> triangles)
    {
        var parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length < 4)
        {
            return;
        }

        var face = new int[parts.Length - 1];
        for (var i = 1; i < parts.Length; i++)
        {
            var vertex = ParseFaceVertex(parts[i], sourcePositions.Count, sourceNormals.Count);
            if (!vertices.TryGetValue(vertex, out var renderIndex))
            {
                renderIndex = positions.Count;
                vertices.Add(vertex, renderIndex);
                positions.Add(sourcePositions[vertex.PositionIndex]);
                colors.Add(sourceColors[vertex.PositionIndex]);
                explicitNormals.Add(
                    vertex.NormalIndex >= 0 ? sourceNormals[vertex.NormalIndex] : null);
                plateVertices.Add(sourcePlateVertices[vertex.PositionIndex]);
            }

            face[i - 1] = renderIndex;
        }

        for (var i = 1; i < face.Length - 1; i++)
        {
            triangles.Add(face[0]);
            triangles.Add(face[i]);
            triangles.Add(face[i + 1]);
        }
    }

    private static ObjVertex ParseFaceVertex(string token, int positionCount, int normalCount)
    {
        var fields = token.Split('/');
        var positionIndex = ResolveObjIndex(fields[0], positionCount, token);
        var normalIndex = fields.Length >= 3 && fields[2].Length > 0
            ? ResolveObjIndex(fields[2], normalCount, token)
            : -1;
        return new ObjVertex(positionIndex, normalIndex);
    }

    private static int ResolveObjIndex(string value, int count, string token)
    {
        var objIndex = int.Parse(value, CultureInfo.InvariantCulture);
        var zeroBased = objIndex > 0 ? objIndex - 1 : count + objIndex;
        if (zeroBased < 0 || zeroBased >= count)
        {
            throw new InvalidOperationException($"OBJ face references invalid vertex index: {token}");
        }

        return zeroBased;
    }

    private static float ParseFloat(string value)
    {
        if (!float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var number)
            || !float.IsFinite(number))
            throw new InvalidDataException($"Invalid OBJ number: {value}");
        return number;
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
        var extent = max - min;
        var maxDimension = MathF.Max(0.001f, MathF.Max(extent.X, MathF.Max(extent.Y, extent.Z)));
        var scale = 4.8f / maxDimension;
        for (var i = 0; i < positions.Count; i++)
        {
            positions[i] = (positions[i] - center) * scale;
        }
    }

    private static Vector3[] MergeNormals(
        IReadOnlyList<Vector3?> explicitNormals,
        IReadOnlyList<Vector3> calculatedNormals)
    {
        var result = new Vector3[calculatedNormals.Count];
        for (var i = 0; i < result.Length; i++)
        {
            var normal = explicitNormals[i];
            result[i] = normal.HasValue && normal.Value.LengthSquared > 1e-10f
                ? Vector3.Normalize(normal.Value)
                : calculatedNormals[i];
        }

        return result;
    }

    private static Vector3[] CalculateNormals(IReadOnlyList<Vector3> positions, IReadOnlyList<int> triangles)
    {
        var normals = new Vector3[positions.Count];
        for (var i = 0; i < triangles.Count; i += 3)
        {
            var a = triangles[i];
            var b = triangles[i + 1];
            var c = triangles[i + 2];
            var edgeOne = positions[b] - positions[a];
            var edgeTwo = positions[c] - positions[a];
            var faceNormal = Vector3.Cross(edgeOne, edgeTwo);
            if (faceNormal.LengthSquared < 1e-22f)
            {
                continue;
            }

            normals[a] += faceNormal;
            normals[b] += faceNormal;
            normals[c] += faceNormal;
        }

        for (var i = 0; i < normals.Length; i++)
        {
            normals[i] = normals[i].LengthSquared > 1e-22f
                ? Vector3.Normalize(normals[i])
                : Vector3.UnitY;
        }

        return normals;
    }

    private static float[] BuildVertexData(
        IReadOnlyList<Vector3> positions,
        IReadOnlyList<Vector3> normals,
        IReadOnlyList<Vector3> colors,
        IReadOnlyList<Vector3> plateData)
    {
        const int floatsPerVertex = 12;
        var result = new float[positions.Count * floatsPerVertex];
        for (var i = 0; i < positions.Count; i++)
        {
            var offset = i * floatsPerVertex;
            result[offset] = positions[i].X;
            result[offset + 1] = positions[i].Y;
            result[offset + 2] = positions[i].Z;
            result[offset + 3] = normals[i].X;
            result[offset + 4] = normals[i].Y;
            result[offset + 5] = normals[i].Z;
            result[offset + 6] = colors[i].X;
            result[offset + 7] = colors[i].Y;
            result[offset + 8] = colors[i].Z;
            result[offset + 9] = plateData[i].X;
            result[offset + 10] = plateData[i].Y;
            result[offset + 11] = plateData[i].Z;
        }

        return result;
    }

    private static Vector3[] BuildPlateData(
        IReadOnlyList<Vector3> positions,
        IReadOnlyList<bool> plateVertices)
    {
        var result = new Vector3[positions.Count];
        var plateIndices = Enumerable.Range(0, positions.Count)
            .Where(index => plateVertices[index])
            .ToArray();
        if (plateIndices.Length == 0)
        {
            return result;
        }

        var minY = plateIndices.Min(index => positions[index].Y);
        var maxY = plateIndices.Max(index => positions[index].Y);
        var minZ = plateIndices.Min(index => positions[index].Z);
        var maxZ = plateIndices.Max(index => positions[index].Z);
        var inverseHeight = 1f / MathF.Max(0.001f, maxY - minY);
        var inverseWidth = 1f / MathF.Max(0.001f, maxZ - minZ);

        foreach (var index in plateIndices)
        {
            var position = positions[index];
            var u = (maxZ - position.Z) * inverseWidth;
            var v = (position.Y - minY) * inverseHeight;
            result[index] = new Vector3(u, v, 1f);
        }

        return result;
    }

    private static uint[] BuildWireIndices(IReadOnlyList<int> triangles, int vertexCount)
    {
        const int denseMeshThreshold = 750_000;
        const int sampledTriangleTarget = 250_000;
        var triangleCount = triangles.Count / 3;
        var triangleStep = triangleCount <= denseMeshThreshold
            ? 1
            : Math.Max(
                1,
                (int)Math.Ceiling(triangleCount / (double)sampledTriangleTarget));

        var incidentFaces = new int[vertexCount];
        for (var i = 0; i < triangles.Count; i++)
        {
            incidentFaces[triangles[i]]++;
        }

        var edges = new HashSet<Edge>();
        for (var triangleIndex = 0; triangleIndex < triangleCount; triangleIndex += triangleStep)
        {
            var i = triangleIndex * 3;
            AddEdge(triangles[i], triangles[i + 1]);
            AddEdge(triangles[i + 1], triangles[i + 2]);
            AddEdge(triangles[i + 2], triangles[i]);
        }

        var result = new uint[edges.Count * 2];
        var offset = 0;
        foreach (var edge in edges)
        {
            result[offset++] = checked((uint)edge.A);
            result[offset++] = checked((uint)edge.B);
        }

        return result;

        void AddEdge(int a, int b)
        {
            if (a == b || incidentFaces[a] > 24 || incidentFaces[b] > 24)
            {
                return;
            }

            edges.Add(new Edge(a, b));
        }
    }

    private static (uint[] Opaque, uint[] TransparentGlass) SplitTransparentGlassIndices(
        IReadOnlyList<int> triangles,
        IReadOnlyList<Vector3> colors, bool mazda)
    {
        var opaque = new List<uint>(triangles.Count);
        var transparentGlass = new List<uint>();
        var mazdaGlassColor = new Vector3(0.160f, 0.180f, 0.200f);

        for (var i = 0; i < triangles.Count; i += 3)
        {
            var a = triangles[i];
            var b = triangles[i + 1];
            var c = triangles[i + 2];
            var destination = mazda && IsMazdaGlass(colors[a])
                && IsMazdaGlass(colors[b])
                && IsMazdaGlass(colors[c])
                    ? transparentGlass
                    : opaque;
            destination.Add(checked((uint)a));
            destination.Add(checked((uint)b));
            destination.Add(checked((uint)c));
        }

        return (opaque.ToArray(), transparentGlass.ToArray());

        bool IsMazdaGlass(Vector3 color)
        {
            return Vector3.DistanceSquared(color, mazdaGlassColor) < 1e-6f;
        }
    }

    private readonly record struct ObjVertex(int PositionIndex, int NormalIndex);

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
