using Lumina.Data.Files;
using Lumina.Data.Parsing.Layer;
using System.Buffers.Binary;

namespace BossMod.Pathfinding.Mesh;

public enum ControllableSharedGroupMode
{
    Include,
    Skip,
    FloorsOnly
}

public sealed record class CollisionSceneSettings
{
    public bool IncludeTerrain = true;
    public bool IncludeBgParts = true;
    public bool IncludeBgBoxCollision = true;
    public bool DeriveSharedGroupMemberCollision;
    public ControllableSharedGroupMode ControllableSharedGroups = ControllableSharedGroupMode.Include;
    public float FloorMinNormalY = 0.57f;
    public bool IncludeCollisionBoxes = true;
    public bool IncludeSharedGroups = true;
    public bool SkipFestivalLayers = true;
    public int MaxSharedGroupDepth = 8;
    public ulong ExcludeMaterialMask;
    public bool TrackSources;
    public HashSet<uint> ExcludeInstanceIds = [];
    public string[] LayoutFiles = ["bg", "planmap", "planevent", "planner", "planlive"];
}

public sealed class CollisionAssetCache
{
    public readonly ConcurrentDictionary<string, PcbMesh> Pcbs = new(StringComparer.Ordinal);
    public readonly ConcurrentDictionary<string, SgbFile?> Sgbs = new(StringComparer.Ordinal);
    public readonly ConcurrentDictionary<string, (Vector3, Vector3)?> ModelBounds = new(StringComparer.Ordinal);
}

public sealed class CollisionScene
{
    public readonly record struct Source(string Layout, string Layer, int Depth, LayerCommon.InstanceObject Object, LayerCommon.InstanceObject? Root, int Start, int End);

    public readonly List<CollisionTriangle> Triangles = [];
    public readonly List<Source> Sources = [];
    public readonly Vector3 CullMin;
    public readonly Vector3 CullMax;
    public int MeshesLoaded { get; private set; }

    private readonly Lumina.GameData _data;
    private readonly CollisionSceneSettings _settings;
    private readonly CollisionAssetCache _cache;
    private string _currentLayout = "";
    private readonly Stack<string> _layerNames = new();
    private LayerCommon.InstanceObject? _currentRoot;
    private bool _floorsOnly;

    private CollisionScene(Lumina.GameData data, Vector3 cullMin, Vector3 cullMax, CollisionSceneSettings settings, CollisionAssetCache cache)
    {
        _data = data;
        CullMin = cullMin;
        CullMax = cullMax;
        _settings = settings;
        _cache = cache;
    }

    public static string? LevelPath(uint territory)
    {
        var bg = Service.LuminaRow<Lumina.Excel.Sheets.TerritoryType>(territory)?.Bg.ToString();
        if (string.IsNullOrEmpty(bg))
        {
            return null;
        }
        var sep = bg.LastIndexOf('/');
        return sep > 0 ? bg[..sep] : null;
    }

    public static CollisionScene Build(Lumina.GameData data, uint territory, Vector3 cullMin, Vector3 cullMax, CollisionSceneSettings? settings = null, CollisionAssetCache? cache = null)
    {
        var scene = new CollisionScene(data, cullMin, cullMax, settings ?? new(), cache ?? new());
        var level = LevelPath(territory);
        if (level == null)
        {
            return scene;
        }

        if (scene._settings.IncludeTerrain)
        {
            var sep = level.LastIndexOf('/');
            if (sep > 0)
            {
                scene.AddTerrain($"bg/{level[..sep]}/collision/");
            }
        }

        foreach (var name in scene._settings.LayoutFiles)
        {
            var path = $"bg/{level}/{name}.lgb";
            if (!data.FileExists(path))
            {
                continue;
            }
            LgbFile? lgb;
            try
            {
                lgb = data.GetFile<LgbFile>(path);
            }
            catch (Exception ex)
            {
                Service.Log($"[CollisionScene] failed to load {path}: {ex.Message}");
                continue;
            }
            if (lgb == null)
            {
                continue;
            }
            scene._currentLayout = name;
            foreach (var layer in lgb.Layers)
            {
                scene.AddLayer(layer, Matrix4x4.Identity, 0);
            }
        }

        return scene;
    }

    private void AddTerrain(string root)
    {
        var listPath = root + "list.pcb";
        if (!_data.FileExists(listPath))
        {
            return;
        }
        var list = _data.GetFile(listPath)?.Data;
        if (list == null || list.Length < 0x20)
        {
            return;
        }
        var span = list.AsSpan();
        var count = BinaryPrimitives.ReadInt32LittleEndian(span);
        for (var i = 0; i < count; ++i)
        {
            var off = 0x20 + i * 0x20;
            if (off + 0x20 > span.Length)
            {
                break;
            }
            var entry = span[off..];
            var id = BinaryPrimitives.ReadUInt32LittleEndian(entry);
            var min = new Vector3(BinaryPrimitives.ReadSingleLittleEndian(entry[4..]), BinaryPrimitives.ReadSingleLittleEndian(entry[8..]), BinaryPrimitives.ReadSingleLittleEndian(entry[12..]));
            var max = new Vector3(BinaryPrimitives.ReadSingleLittleEndian(entry[16..]), BinaryPrimitives.ReadSingleLittleEndian(entry[20..]), BinaryPrimitives.ReadSingleLittleEndian(entry[24..]));
            if (!Overlaps(min, max))
            {
                continue;
            }
            AddMesh(LoadPcb($"{root}tr{id:d4}.pcb"), Matrix4x4.Identity);
        }
    }

    private void AddLayer(LayerCommon.Layer layer, Matrix4x4 parent, int depth)
    {
        if (_settings.SkipFestivalLayers && layer.FestivalID != 0)
        {
            return;
        }
        _layerNames.Push(layer.Name ?? "");
        foreach (var obj in layer.InstanceObjects)
        {
            AddObject(obj, parent, depth);
        }
        _layerNames.Pop();
    }

    private void AddObject(LayerCommon.InstanceObject obj, Matrix4x4 parent, int depth)
    {
        if (depth == 0 && _settings.ExcludeInstanceIds.Contains(obj.InstanceId))
        {
            return;
        }
        var prevRoot = _currentRoot;
        if (depth == 0)
        {
            _currentRoot = obj;
        }
        var start = Triangles.Count;
        AddObjectGeometry(obj, parent, depth);
        if (Triangles.Count > start && _settings.TrackSources)
        {
            Sources.Add(new(_currentLayout, _layerNames.Peek(), depth, obj, _currentRoot, start, Triangles.Count));
        }
        _currentRoot = prevRoot;
    }

    private void AddObjectGeometry(LayerCommon.InstanceObject obj, Matrix4x4 parent, int depth)
    {
        var world = TransformMatrix(obj.Transform) * parent;
        switch (obj.AssetType)
        {
            case LayerEntryType.BG when _settings.IncludeBgParts && obj.Object is LayerCommon.BGInstanceObject bg:
                AddBg(bg, world, depth);
                break;
            case LayerEntryType.SharedGroup when _settings.IncludeSharedGroups && depth < _settings.MaxSharedGroupDepth && obj.Object is LayerCommon.SharedGroupInstanceObject sg:
                var controllable = sg.IsCollisionControllableWithoutEObj != 0;
                if (controllable && _settings.ControllableSharedGroups == ControllableSharedGroupMode.Skip)
                {
                    break;
                }
                if (!string.IsNullOrEmpty(sg.AssetPath) && LoadSgb(sg.AssetPath) is { } sgb)
                {
                    var prevFloorsOnly = _floorsOnly;
                    _floorsOnly |= controllable && _settings.ControllableSharedGroups == ControllableSharedGroupMode.FloorsOnly;
                    foreach (var group in sgb.LayerGroups)
                    {
                        foreach (var layer in group.Layers)
                        {
                            AddLayer(layer, world, depth + 1);
                        }
                    }
                    _floorsOnly = prevFloorsOnly;
                }
                break;
            case LayerEntryType.CollisionBox when _settings.IncludeCollisionBoxes && !_floorsOnly && obj.Object is LayerCommon.CollisionBoxInstanceObject cb:
                AddCollisionBox(cb, world);
                break;
        }
    }

    private void AddBg(LayerCommon.BGInstanceObject bg, Matrix4x4 world, int depth)
    {
        switch (bg.CollisionType)
        {
            case ModelCollisionType.None when depth > 0 && _settings.DeriveSharedGroupMemberCollision && DerivedCollisionPath(bg.AssetPath) is { } derived:
                AddMesh(LoadPcb(derived), world);
                break;
            case ModelCollisionType.Replace when !string.IsNullOrEmpty(bg.CollisionAssetPath):
                AddMesh(LoadPcb(bg.CollisionAssetPath), world);
                break;
            case ModelCollisionType.Box when _settings.IncludeBgBoxCollision && !string.IsNullOrEmpty(bg.AssetPath):
                if (LoadModelBounds(bg.AssetPath) is var (min, max))
                {
                    var center = (min + max) * 0.5f;
                    var half = (max - min) * 0.5f;
                    AddBox(Matrix4x4.CreateScale(half) * Matrix4x4.CreateTranslation(center) * world);
                }
                break;
        }
    }

    private string? DerivedCollisionPath(string asset)
    {
        if (string.IsNullOrEmpty(asset) || !asset.EndsWith(".mdl", StringComparison.Ordinal) || !asset.Contains("/bgparts/", StringComparison.Ordinal))
        {
            return null;
        }
        var derived = asset.Replace("/bgparts/", "/collision/", StringComparison.Ordinal)[..^4] + ".pcb";
        return _data.FileExists(derived) ? derived : null;
    }

    private (Vector3, Vector3)? LoadModelBounds(string path) => _cache.ModelBounds.GetOrAdd(path, p =>
    {
        try
        {
            if (!_data.FileExists(p) || _data.GetFile<Lumina.Data.Files.MdlFile>(p) is not { } mdl)
            {
                return null;
            }
            var bb = mdl.ModelBoundingBoxes;
            var min = new Vector3(bb.Min[0], bb.Min[1], bb.Min[2]);
            var max = new Vector3(bb.Max[0], bb.Max[1], bb.Max[2]);
            return min.X <= max.X && min.Y <= max.Y && min.Z <= max.Z ? (min, max) : null;
        }
        catch (Exception ex)
        {
            Service.Log($"[CollisionScene] failed to load {p}: {ex.Message}");
            return null;
        }
    });

    private void AddCollisionBox(LayerCommon.CollisionBoxInstanceObject cb, Matrix4x4 world)
    {
        if (!string.IsNullOrEmpty(cb.CollisionAssetPath))
        {
            AddMesh(LoadPcb(cb.CollisionAssetPath), world);
            return;
        }
        switch (cb.ParentData.TriggerBoxShape)
        {
            case TriggerBoxShape.TriggerBoxShapeBox:
                AddBox(world);
                break;
            case TriggerBoxShape.TriggerBoxShapeCylinder:
                AddCylinder(world);
                break;
            case TriggerBoxShape.TriggerBoxShapeSphere:
                AddSphere(world);
                break;
            case TriggerBoxShape.TriggerBoxShapeBoard:
            case TriggerBoxShape.TriggerBoxShapeBoardBothSides:
                AddBoard(world);
                break;
        }
    }

    private void AddMesh(PcbMesh mesh, Matrix4x4 world)
    {
        if (mesh.Triangles.Length == 0 || !Overlaps(TransformBounds(mesh.BoundsMin, mesh.BoundsMax, world, out var wmax), wmax))
        {
            return;
        }
        ++MeshesLoaded;
        var identity = world.IsIdentity;
        var mask = _settings.ExcludeMaterialMask;
        foreach (var t in mesh.Triangles)
        {
            if ((t.Material & mask) != 0)
            {
                continue;
            }
            if (identity)
            {
                AddTriangle(t.A, t.B, t.C, t.Material);
            }
            else
            {
                AddTriangle(Vector3.Transform(t.A, world), Vector3.Transform(t.B, world), Vector3.Transform(t.C, world), t.Material);
            }
        }
    }

    private void AddTriangle(Vector3 a, Vector3 b, Vector3 c, ulong material)
    {
        var min = Vector3.Min(a, Vector3.Min(b, c));
        var max = Vector3.Max(a, Vector3.Max(b, c));
        if (!Overlaps(min, max))
        {
            return;
        }
        if (_floorsOnly)
        {
            var n = Vector3.Cross(b - a, c - a);
            var len = n.Length();
            if (len < 1e-9f || MathF.Abs(n.Y) / len < _settings.FloorMinNormalY)
            {
                return;
            }
        }
        Triangles.Add(new(a, b, c, material));
    }

    private void AddQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
    {
        AddTriangle(a, b, c, 0);
        AddTriangle(a, c, d, 0);
    }

    private void AddBox(Matrix4x4 m)
    {
        if (!Overlaps(TransformBounds(new(-1), new(1), m, out var wmax), wmax))
        {
            return;
        }
        Vector3 v(float x, float y, float z) => Vector3.Transform(new Vector3(x, y, z), m);
        var p000 = v(-1, -1, -1);
        var p100 = v(1, -1, -1);
        var p010 = v(-1, 1, -1);
        var p110 = v(1, 1, -1);
        var p001 = v(-1, -1, 1);
        var p101 = v(1, -1, 1);
        var p011 = v(-1, 1, 1);
        var p111 = v(1, 1, 1);
        AddQuad(p000, p100, p110, p010);
        AddQuad(p001, p011, p111, p101);
        AddQuad(p000, p010, p011, p001);
        AddQuad(p100, p101, p111, p110);
        AddQuad(p010, p110, p111, p011);
        AddQuad(p000, p001, p101, p100);
    }

    private void AddCylinder(Matrix4x4 m)
    {
        if (!Overlaps(TransformBounds(new(-1), new(1), m, out var wmax), wmax))
        {
            return;
        }
        const int Segments = 24;
        var top = Vector3.Transform(new Vector3(0, 1, 0), m);
        var bottom = Vector3.Transform(new Vector3(0, -1, 0), m);
        for (var i = 0; i < Segments; ++i)
        {
            var a0 = i * MathF.Tau / Segments;
            var a1 = (i + 1) * MathF.Tau / Segments;
            var b0 = Vector3.Transform(new Vector3(MathF.Sin(a0), -1, MathF.Cos(a0)), m);
            var b1 = Vector3.Transform(new Vector3(MathF.Sin(a1), -1, MathF.Cos(a1)), m);
            var t0 = Vector3.Transform(new Vector3(MathF.Sin(a0), 1, MathF.Cos(a0)), m);
            var t1 = Vector3.Transform(new Vector3(MathF.Sin(a1), 1, MathF.Cos(a1)), m);
            AddQuad(b0, b1, t1, t0);
            AddTriangle(top, t0, t1, 0);
            AddTriangle(bottom, b1, b0, 0);
        }
    }

    private void AddSphere(Matrix4x4 m)
    {
        if (!Overlaps(TransformBounds(new(-1), new(1), m, out var wmax), wmax))
        {
            return;
        }
        const int Rings = 8;
        const int Segments = 16;
        Vector3 v(int ring, int seg)
        {
            var phi = ring * MathF.PI / Rings;
            var theta = seg * MathF.Tau / Segments;
            return Vector3.Transform(new Vector3(MathF.Sin(phi) * MathF.Sin(theta), MathF.Cos(phi), MathF.Sin(phi) * MathF.Cos(theta)), m);
        }
        for (var r = 0; r < Rings; ++r)
        {
            for (var s = 0; s < Segments; ++s)
            {
                AddQuad(v(r, s), v(r, s + 1), v(r + 1, s + 1), v(r + 1, s));
            }
        }
    }

    private void AddBoard(Matrix4x4 m)
    {
        if (!Overlaps(TransformBounds(new(-1), new(1), m, out var wmax), wmax))
        {
            return;
        }
        AddQuad(Vector3.Transform(new Vector3(-1, -1, 0), m), Vector3.Transform(new Vector3(1, -1, 0), m), Vector3.Transform(new Vector3(1, 1, 0), m), Vector3.Transform(new Vector3(-1, 1, 0), m));
    }

    private PcbMesh LoadPcb(string path) => _cache.Pcbs.GetOrAdd(path, p =>
    {
        try
        {
            return _data.FileExists(p) && _data.GetFile(p)?.Data is { } bytes ? PcbMesh.Parse(bytes) : PcbMesh.Empty;
        }
        catch (Exception ex)
        {
            Service.Log($"[CollisionScene] failed to parse {p}: {ex.Message}");
            return PcbMesh.Empty;
        }
    });

    private SgbFile? LoadSgb(string path) => _cache.Sgbs.GetOrAdd(path, p =>
    {
        try
        {
            return _data.FileExists(p) ? _data.GetFile<SgbFile>(p) : null;
        }
        catch (Exception ex)
        {
            Service.Log($"[CollisionScene] failed to load {p}: {ex.Message}");
            return null;
        }
    });

    private bool Overlaps(Vector3 min, Vector3 max)
        => min.X <= CullMax.X && max.X >= CullMin.X && min.Y <= CullMax.Y && max.Y >= CullMin.Y && min.Z <= CullMax.Z && max.Z >= CullMin.Z;

    private static Vector3 TransformBounds(Vector3 min, Vector3 max, Matrix4x4 m, out Vector3 wmax)
    {
        var wmin = new Vector3(float.MaxValue);
        wmax = new Vector3(float.MinValue);
        for (var i = 0; i < 8; ++i)
        {
            var p = Vector3.Transform(new Vector3((i & 1) != 0 ? max.X : min.X, (i & 2) != 0 ? max.Y : min.Y, (i & 4) != 0 ? max.Z : min.Z), m);
            wmin = Vector3.Min(wmin, p);
            wmax = Vector3.Max(wmax, p);
        }
        return wmin;
    }

    public static Matrix4x4 TransformMatrix(Lumina.Data.Parsing.Common.Transformation t)
        => Matrix4x4.CreateScale(t.Scale.X, t.Scale.Y, t.Scale.Z)
        * Matrix4x4.CreateRotationX(t.Rotation.X)
        * Matrix4x4.CreateRotationY(t.Rotation.Y)
        * Matrix4x4.CreateRotationZ(t.Rotation.Z)
        * Matrix4x4.CreateTranslation(t.Translation.X, t.Translation.Y, t.Translation.Z);
}
