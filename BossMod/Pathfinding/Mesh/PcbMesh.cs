using System.Buffers.Binary;

namespace BossMod.Pathfinding.Mesh;

public readonly record struct CollisionTriangle(Vector3 A, Vector3 B, Vector3 C, ulong Material);

public sealed class PcbMesh
{
    public static readonly PcbMesh Empty = new([], new(float.MaxValue), new(float.MinValue));

    public readonly CollisionTriangle[] Triangles;
    public readonly Vector3 BoundsMin;
    public readonly Vector3 BoundsMax;

    public PcbMesh(CollisionTriangle[] triangles, Vector3 boundsMin, Vector3 boundsMax)
    {
        Triangles = triangles;
        BoundsMin = boundsMin;
        BoundsMax = boundsMax;
    }

    public static PcbMesh Parse(ReadOnlySpan<byte> data)
    {
        if (data.Length < 0x40)
        {
            return Empty;
        }

        var magic = BinaryPrimitives.ReadInt32LittleEndian(data);
        var version = BinaryPrimitives.ReadInt32LittleEndian(data[4..]);
        if (magic != 0 || version is not (1 or 4))
        {
            return Empty;
        }

        var triangles = new List<CollisionTriangle>();
        var min = new Vector3(float.MaxValue);
        var max = new Vector3(float.MinValue);
        var visited = new HashSet<int>();
        var stack = new Stack<int>();
        stack.Push(0x10);
        while (stack.Count > 0)
        {
            var offset = stack.Pop();
            if (offset < 0x10 || offset + 0x30 > data.Length || !visited.Add(offset))
            {
                continue;
            }

            var node = data[offset..];
            var child1 = BinaryPrimitives.ReadInt32LittleEndian(node[0x08..]);
            var child2 = BinaryPrimitives.ReadInt32LittleEndian(node[0x0C..]);
            var nodeMin = ReadVector(node[0x10..]);
            var nodeMax = ReadVector(node[0x1C..]);
            int numCompressed = BinaryPrimitives.ReadUInt16LittleEndian(node[0x28..]);
            int numPolys = BinaryPrimitives.ReadUInt16LittleEndian(node[0x2A..]);
            int numRaw = BinaryPrimitives.ReadUInt16LittleEndian(node[0x2C..]);
            var rawStart = 0x30;
            var compressedStart = rawStart + numRaw * 12;
            var polyStart = compressedStart + numCompressed * 6;
            var nodeEnd = polyStart + numPolys * 12;
            if (nodeEnd <= node.Length && numPolys > 0)
            {
                var numVerts = numRaw + numCompressed;
                var verts = new Vector3[numVerts];
                for (var i = 0; i < numRaw; ++i)
                {
                    verts[i] = ReadVector(node[(rawStart + i * 12)..]);
                }
                var scale = (nodeMax - nodeMin) / 65535f;
                for (var i = 0; i < numCompressed; ++i)
                {
                    var c = node[(compressedStart + i * 6)..];
                    verts[numRaw + i] = nodeMin + scale * new Vector3(BinaryPrimitives.ReadUInt16LittleEndian(c), BinaryPrimitives.ReadUInt16LittleEndian(c[2..]), BinaryPrimitives.ReadUInt16LittleEndian(c[4..]));
                }
                for (var i = 0; i < numPolys; ++i)
                {
                    var p = node[(polyStart + i * 12)..];
                    int i0 = p[0], i1 = p[1], i2 = p[2];
                    if (i0 >= numVerts || i1 >= numVerts || i2 >= numVerts)
                    {
                        continue;
                    }
                    var a = verts[i0];
                    var b = verts[i1];
                    var cc = verts[i2];
                    triangles.Add(new(a, b, cc, BinaryPrimitives.ReadUInt64LittleEndian(p[4..])));
                    min = Vector3.Min(min, Vector3.Min(a, Vector3.Min(b, cc)));
                    max = Vector3.Max(max, Vector3.Max(a, Vector3.Max(b, cc)));
                }
            }

            if (child1 != 0)
            {
                stack.Push(offset + child1);
            }
            if (child2 != 0)
            {
                stack.Push(offset + child2);
            }
        }

        return triangles.Count > 0 ? new([.. triangles], min, max) : Empty;
    }

    private static Vector3 ReadVector(ReadOnlySpan<byte> s) => new(BinaryPrimitives.ReadSingleLittleEndian(s), BinaryPrimitives.ReadSingleLittleEndian(s[4..]), BinaryPrimitives.ReadSingleLittleEndian(s[8..]));
}
