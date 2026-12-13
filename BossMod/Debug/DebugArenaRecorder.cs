using Dalamud.Bindings.ImGui;
using Dalamud.Game.ClientState.Keys;
using System.Globalization;

namespace BossMod;

sealed class DebugArenaRecorder
{
    private sealed class RecordedPolygon
    {
        public readonly List<Vector3> Vertices = [];
        public bool IsCutout;
    }

    private static readonly VirtualKey[] Hotkeys =
    [
        VirtualKey.F6,
        VirtualKey.F7,
        VirtualKey.F8,
        VirtualKey.F9,
        VirtualKey.F10,
        VirtualKey.INSERT,
        VirtualKey.HOME,
        VirtualKey.END
    ];

    private static readonly string[] HotkeyNames =
    [
        "F6",
        "F7",
        "F8",
        "F9",
        "F10",
        "Insert",
        "Home",
        "End"
    ];

    private readonly List<RecordedPolygon> _polygons = [new()];
    private int _activeIndex;
    private bool _autoRecord;
    private float _autoMinDist = 1.5f;
    private bool _hotkeyEnabled = true;
    private int _hotkeyIndex = 1;
    private bool _prevHotkeyDown;
    private int _decimals = 2;
    private float _simplifyTolerance = 0.25f;
    private bool _showWorldOverlay = true;
    private bool _showJoinedPreview = true;
    private bool _showLabels = true;
    private bool _showPreviewLine = true;
    private bool _closeLoop = true;
    private bool _boundsDirty = true;
    private ArenaBoundsCustom? _joinedBounds;
    private string? _joinedError;
    private string _statusMessage = string.Empty;

    private RecordedPolygon ActivePolygon
    {
        get
        {
            if (_polygons.Count == 0)
            {
                _polygons.Add(new());
                _activeIndex = 0;
            }
            _activeIndex = Math.Clamp(_activeIndex, 0, _polygons.Count - 1);
            return _polygons[_activeIndex];
        }
    }

    public void UpdateAndDrawOverlay()
    {
        var player = Service.ObjectTable.LocalPlayer;
        if (player != null)
        {
            if (_hotkeyEnabled)
            {
                var down = Service.KeyState[Hotkeys[_hotkeyIndex]];
                if (down && !_prevHotkeyDown)
                {
                    AddVertex(player.Position);
                }

                _prevHotkeyDown = down;
            }
            else
            {
                _prevHotkeyDown = false;
            }

            if (_autoRecord)
            {
                var verts = ActivePolygon.Vertices;
                if (verts.Count == 0 || DistanceXZ(verts[^1], player.Position) >= _autoMinDist)
                {
                    AddVertex(player.Position);
                }
            }
        }
        else
        {
            _prevHotkeyDown = false;
        }

        EnsureJoinedBounds();

        if (!_showWorldOverlay || Camera.Instance == null)
        {
            return;
        }

        var cam = Camera.Instance;
        var defaultY = player?.Position.Y ?? 0f;
        for (var i = 0; i < _polygons.Count; ++i)
        {
            if (_polygons[i].Vertices.Count > 0)
            {
                defaultY = _polygons[i].Vertices[0].Y;
                break;
            }
        }

        for (var pi = 0; pi < _polygons.Count; ++pi)
        {
            var poly = _polygons[pi];
            var verts = poly.Vertices;
            var color = poly.IsCutout ? Colors.Danger : (pi == _activeIndex ? Colors.Safe : Colors.Object);
            var thickness = pi == _activeIndex ? 2.5f : 1.5f;

            for (var vi = 0; vi < verts.Count; ++vi)
            {
                var p = verts[vi];
                cam.DrawWorldCircle(p, 0.25f, color, thickness);
                if (_showLabels)
                {
                    var label = _polygons.Count > 1 ? $"{pi}:{vi}" : $"{vi}";
                    cam.DrawWorldTextBillboard(p + new Vector3(0, 0.35f, 0), label, color);
                }
                if (vi + 1 < verts.Count)
                {
                    cam.DrawWorldLine(p, verts[vi + 1], color, thickness);
                }
            }

            if (_closeLoop && verts.Count >= 3)
            {
                cam.DrawWorldLine(verts[^1], verts[0], color, thickness);
            }

            if (pi == _activeIndex && _showPreviewLine && player != null && verts.Count > 0)
            {
                cam.DrawWorldLine(verts[^1], player.Position, Colors.PC, 1.5f);
                if (_closeLoop && verts.Count >= 2)
                {
                    cam.DrawWorldLine(player.Position, verts[0], Colors.Shadows, 1.5f);
                }
            }
        }

        if (_showJoinedPreview && _joinedBounds != null)
        {
            cam.DrawWorldPoly(new(_joinedBounds.Center.X, defaultY, _joinedBounds.Center.Z), _joinedBounds.Shape, Colors.Border, 2f);
        }
    }

    public void Draw()
    {
        var player = Service.ObjectTable.LocalPlayer;
        if (player != null)
        {
            ImGui.TextUnformatted($"Player Pos: ({player.Position.X.ToString("F3", CultureInfo.InvariantCulture)}, {player.Position.Z.ToString("F3", CultureInfo.InvariantCulture)}) Y={player.Position.Y.ToString("F2", CultureInfo.InvariantCulture)}");
        }
        else
        {
            ImGui.TextUnformatted("Player Pos: <unavailable>");
        }

        if (ImGui.Button("Add Vertex") && player != null)
        {
            AddVertex(player.Position);
        }

        ImGui.SameLine();
        if (ImGui.Button("Undo") && ActivePolygon.Vertices.Count > 0)
        {
            ActivePolygon.Vertices.RemoveAt(ActivePolygon.Vertices.Count - 1);
            MarkDirty($"Removed last vertex from polygon {_activeIndex}");
        }
        ImGui.SameLine();
        if (ImGui.Button("Clear") && ActivePolygon.Vertices.Count > 0)
        {
            ActivePolygon.Vertices.Clear();
            MarkDirty($"Cleared polygon {_activeIndex}");
        }
        ImGui.SameLine();
        if (ImGui.Button("Reverse") && ActivePolygon.Vertices.Count > 1)
        {
            ActivePolygon.Vertices.Reverse();
            MarkDirty($"Reversed polygon {_activeIndex}");
        }

        ImGui.SetNextItemWidth(90);
        ImGui.DragFloat("##simplify_tol", ref _simplifyTolerance, 0.05f, 0.05f, 5f, "%.2f");
        ImGui.SameLine();
        if (ImGui.Button("Simplify") && ActivePolygon.Vertices.Count > 3)
        {
            SimplifyActive();
        }

        ImGui.Checkbox("Auto-record", ref _autoRecord);
        ImGui.SameLine();
        ImGui.SetNextItemWidth(90);
        ImGui.DragFloat("Min dist", ref _autoMinDist, 0.1f, 0.25f, 20f, "%.2f");
        ImGui.SameLine();
        ImGui.SetNextItemWidth(90);
        ImGui.SliderInt("Decimals", ref _decimals, 0, 3);

        ImGui.Checkbox("Hotkey", ref _hotkeyEnabled);
        ImGui.SameLine();
        ImGui.SetNextItemWidth(90);
        if (ImGui.BeginCombo("##hotkey", HotkeyNames[_hotkeyIndex]))
        {
            for (var i = 0; i < HotkeyNames.Length; ++i)
            {
                if (ImGui.Selectable(HotkeyNames[i], i == _hotkeyIndex))
                {
                    _hotkeyIndex = i;
                }
            }
            ImGui.EndCombo();
        }

        ImGui.Checkbox("3D overlay", ref _showWorldOverlay);
        ImGui.SameLine();
        ImGui.Checkbox("Joined preview", ref _showJoinedPreview);
        ImGui.SameLine();
        ImGui.Checkbox("Labels", ref _showLabels);
        ImGui.SameLine();
        ImGui.Checkbox("Preview line", ref _showPreviewLine);
        ImGui.SameLine();
        ImGui.Checkbox("Close loop", ref _closeLoop);

        DrawPolygonControls();

        if (!string.IsNullOrEmpty(_statusMessage))
        {
            ImGui.TextUnformatted(_statusMessage);
        }

        EnsureJoinedBounds();
        if (_joinedBounds != null)
        {
            ImGui.TextUnformatted($"Joined ArenaBoundsCustom: Center=({_joinedBounds.Center.X.ToString("F2", CultureInfo.InvariantCulture)}, {_joinedBounds.Center.Z.ToString("F2", CultureInfo.InvariantCulture)}), Radius={_joinedBounds.Radius.ToString("F2", CultureInfo.InvariantCulture)}, Parts={_joinedBounds.Shape.Parts.Count}");
        }
        else if (!string.IsNullOrEmpty(_joinedError))
        {
            ImGui.TextUnformatted($"Join error: {_joinedError}");
        }
        else
        {
            ImGui.TextUnformatted("Need at least 3 vertices in a union polygon to build ArenaBoundsCustom.");
        }

        DrawExportControls();
        DrawPreview2D(player?.Position);
        DrawVertexTable(player?.Position);
    }

    private void DrawPolygonControls()
    {
        ImGui.SetNextItemWidth(200);
        var active = ActivePolygon;
        var previewLabel = $"Poly {_activeIndex} ({(active.IsCutout ? "Cutout" : "Union")}, {active.Vertices.Count}v)";
        if (ImGui.BeginCombo("Active polygon", previewLabel))
        {
            for (var i = 0; i < _polygons.Count; ++i)
            {
                var p = _polygons[i];
                var label = $"Poly {i} ({(p.IsCutout ? "Cutout" : "Union")}, {p.Vertices.Count}v)";
                if (ImGui.Selectable(label, i == _activeIndex))
                {
                    _activeIndex = i;
                }
            }
            ImGui.EndCombo();
        }

        ImGui.SameLine();
        if (ImGui.Button("+ Union"))
        {
            _polygons.Add(new() { IsCutout = false });
            _activeIndex = _polygons.Count - 1;
            MarkDirty($"Added union polygon {_activeIndex}");
        }
        ImGui.SameLine();
        if (ImGui.Button("+ Cutout"))
        {
            _polygons.Add(new() { IsCutout = true });
            _activeIndex = _polygons.Count - 1;
            MarkDirty($"Added cutout polygon {_activeIndex}");
        }
        ImGui.SameLine();
        if (ImGui.Button("Delete Poly") && _polygons.Count > 1)
        {
            _polygons.RemoveAt(_activeIndex);
            _activeIndex = Math.Clamp(_activeIndex, 0, _polygons.Count - 1);
            MarkDirty("Deleted active polygon");
        }
        ImGui.SameLine();
        if (ImGui.Button("Clear All"))
        {
            _polygons.Clear();
            _polygons.Add(new());
            _activeIndex = 0;
            MarkDirty("Cleared all polygons");
        }

        var isCutout = active.IsCutout;
        if (ImGui.Checkbox("Active is cutout (difference shape)", ref isCutout))
        {
            active.IsCutout = isCutout;
            MarkDirty($"Polygon {_activeIndex} set to {(isCutout ? "cutout" : "union")}");
        }
    }

    private void DrawExportControls()
    {
        if (ImGui.Button("Copy ArenaBoundsCustom"))
        {
            var code = BuildArenaCode();
            ImGui.SetClipboardText(code);
            _statusMessage = "Copied ArenaBoundsCustom C# snippet to clipboard.";
        }
        ImGui.SameLine();
        if (ImGui.Button("Copy WPos[]"))
        {
            var code = BuildVerticesCode(ActivePolygon.Vertices);
            ImGui.SetClipboardText(code);
            _statusMessage = $"Copied Poly {_activeIndex} WPos[] to clipboard.";
        }
        ImGui.SameLine();
        if (ImGui.Button("Copy Joined Contour") && _joinedBounds != null)
        {
            var code = BuildJoinedContourCode(_joinedBounds);
            ImGui.SetClipboardText(code);
            _statusMessage = "Copied joined contour WPos[] to clipboard.";
        }

        if (ImGui.TreeNode("Code preview"))
        {
            var code = BuildArenaCode();
            ImGui.TextUnformatted(code);
            ImGui.TreePop();
        }
    }

    private void DrawPreview2D(Vector3? playerPos)
    {
        if (!ImGui.TreeNode("2D Preview"))
        {
            return;
        }

        const float size = 260f;
        var origin = ImGui.GetCursorScreenPos();
        ImGui.InvisibleButton("##arena_recorder_preview", new(size, size));
        var dl = ImGui.GetWindowDrawList();
        var max = origin + new Vector2(size, size);
        dl.AddRectFilled(origin, max, 0xCC181818u);
        dl.AddRect(origin, max, 0xFF606060u);

        float minX = float.MaxValue, maxX = float.MinValue, minZ = float.MaxValue, maxZ = float.MinValue;
        var hasPoints = false;
        foreach (var poly in _polygons)
        {
            foreach (var v in poly.Vertices)
            {
                minX = MathF.Min(minX, v.X);
                maxX = MathF.Max(maxX, v.X);
                minZ = MathF.Min(minZ, v.Z);
                maxZ = MathF.Max(maxZ, v.Z);
                hasPoints = true;
            }
        }
        if (playerPos is { } pp)
        {
            minX = MathF.Min(minX, pp.X);
            maxX = MathF.Max(maxX, pp.X);
            minZ = MathF.Min(minZ, pp.Z);
            maxZ = MathF.Max(maxZ, pp.Z);
            hasPoints = true;
        }

        if (hasPoints)
        {
            var cx = 0.5f * (minX + maxX);
            var cz = 0.5f * (minZ + maxZ);
            var span = MathF.Max(MathF.Max(maxX - minX, maxZ - minZ), 10f);
            var scale = (size - 24f) / span;
            var centerScreen = origin + new Vector2(size * 0.5f, size * 0.5f);

            Vector2 ToScreen(float x, float z) => centerScreen + new Vector2((x - cx) * scale, (z - cz) * scale);

            for (var pi = 0; pi < _polygons.Count; ++pi)
            {
                var poly = _polygons[pi];
                var verts = poly.Vertices;
                var color = poly.IsCutout ? Colors.Danger : (pi == _activeIndex ? Colors.Safe : Colors.Object);
                for (var i = 0; i < verts.Count; ++i)
                {
                    var a = ToScreen(verts[i].X, verts[i].Z);
                    if (i + 1 < verts.Count)
                    {
                        dl.AddLine(a, ToScreen(verts[i + 1].X, verts[i + 1].Z), color, pi == _activeIndex ? 2f : 1f);
                    }

                    dl.AddCircleFilled(a, 3f, color);
                }
                if (_closeLoop && verts.Count >= 3)
                {
                    dl.AddLine(ToScreen(verts[^1].X, verts[^1].Z), ToScreen(verts[0].X, verts[0].Z), color, pi == _activeIndex ? 2f : 1f);
                }
            }

            if (_showJoinedPreview && _joinedBounds != null)
            {
                foreach (var part in _joinedBounds.Shape.Parts)
                {
                    DrawSpan2D(dl, _joinedBounds.Center, part.Exterior, Colors.Border, ToScreen);
                    for (var hi = 0; hi < part.HoleStarts.Count; ++hi)
                    {
                        DrawSpan2D(dl, _joinedBounds.Center, part.Interior(hi), Colors.Danger, ToScreen);
                    }
                }
            }

            if (playerPos is { } pPos)
            {
                dl.AddCircleFilled(ToScreen(pPos.X, pPos.Z), 4f, Colors.PC);
            }
        }

        ImGui.TreePop();
    }

    private static void DrawSpan2D(ImDrawListPtr dl, WPos center, ReadOnlySpan<WDir> pts, uint color, Func<float, float, Vector2> toScreen)
    {
        if (pts.Length < 2)
        {
            return;
        }

        for (var i = 0; i < pts.Length; ++i)
        {
            var p1 = center + pts[i];
            var p2 = center + pts[(i + 1) % pts.Length];
            dl.AddLine(toScreen(p1.X, p1.Z), toScreen(p2.X, p2.Z), color, 1.5f);
        }
    }

    private void DrawVertexTable(Vector3? playerPos)
    {
        var verts = ActivePolygon.Vertices;
        if (!ImGui.TreeNode($"Vertices ({verts.Count})###vertices_tree"))
        {
            return;
        }

        if (ImGui.BeginTable("##arena_vertices_table", 4, ImGuiTableFlags.Borders | ImGuiTableFlags.RowBg | ImGuiTableFlags.SizingFixedFit))
        {
            ImGui.TableSetupColumn("#");
            ImGui.TableSetupColumn("X");
            ImGui.TableSetupColumn("Z");
            ImGui.TableSetupColumn("Actions");
            ImGui.TableHeadersRow();

            for (var i = 0; i < verts.Count; ++i)
            {
                ImGui.PushID(i);
                ImGui.TableNextRow();
                ImGui.TableNextColumn();
                ImGui.TextUnformatted($"{i}");

                var v = verts[i];
                var changed = false;

                ImGui.TableNextColumn();
                ImGui.SetNextItemWidth(85);
                var x = v.X;
                if (ImGui.DragFloat("##x", ref x, 0.05f, -5000f, 5000f, $"%.{_decimals}f"))
                {
                    v.X = RoundValue(x);
                    changed = true;
                }

                ImGui.TableNextColumn();
                ImGui.SetNextItemWidth(85);
                var z = v.Z;
                if (ImGui.DragFloat("##z", ref z, 0.05f, -5000f, 5000f, $"%.{_decimals}f"))
                {
                    v.Z = RoundValue(z);
                    changed = true;
                }

                if (changed)
                {
                    verts[i] = v;
                    _boundsDirty = true;
                }

                ImGui.TableNextColumn();
                if (ImGui.Button("Set") && playerPos is { } p)
                {
                    verts[i] = RoundXZ(p);
                    MarkDirty($"Updated vertex {i} to player position");
                }
                ImGui.SameLine();
                if (ImGui.Button("+") && playerPos is { } pIns)
                {
                    verts.Insert(i + 1, RoundXZ(pIns));
                    MarkDirty($"Inserted vertex after {i}");
                    ImGui.PopID();
                    break;
                }
                ImGui.SameLine();
                if (ImGui.Button("Up") && i > 0)
                {
                    (verts[i - 1], verts[i]) = (verts[i], verts[i - 1]);
                    MarkDirty($"Moved vertex {i} up");
                    ImGui.PopID();
                    break;
                }
                ImGui.SameLine();
                if (ImGui.Button("Dn") && i + 1 < verts.Count)
                {
                    (verts[i + 1], verts[i]) = (verts[i], verts[i + 1]);
                    MarkDirty($"Moved vertex {i} down");
                    ImGui.PopID();
                    break;
                }
                ImGui.SameLine();
                if (ImGui.Button("Del"))
                {
                    verts.RemoveAt(i);
                    MarkDirty($"Deleted vertex {i}");
                    ImGui.PopID();
                    break;
                }

                ImGui.PopID();
            }

            ImGui.EndTable();
        }

        ImGui.TreePop();
    }

    private void AddVertex(Vector3 rawPos)
    {
        var rounded = RoundXZ(rawPos);
        var verts = ActivePolygon.Vertices;
        if (verts.Count > 0 && MathF.Abs(verts[^1].X - rounded.X) < 1e-4f && MathF.Abs(verts[^1].Z - rounded.Z) < 1e-4f)
        {
            return;
        }

        verts.Add(rounded);
        MarkDirty($"Recorded vertex {verts.Count - 1} in poly {_activeIndex}: ({FormatCoord(rounded.X)}, {FormatCoord(rounded.Z)})");
    }

    private void SimplifyActive()
    {
        var verts = ActivePolygon.Vertices;
        var before = verts.Count;
        var simplified = _closeLoop ? SimplifyClosedLoop(verts, _simplifyTolerance) : RamerDouglasPeucker(verts, _simplifyTolerance);
        if (simplified.Count >= (_closeLoop ? 3 : 2))
        {
            verts.Clear();
            verts.AddRange(simplified);
            MarkDirty($"Simplified poly {_activeIndex}: {before} -> {verts.Count} vertices");
        }
    }

    private static List<Vector3> SimplifyClosedLoop(List<Vector3> pts, float tolerance)
    {
        if (pts.Count <= 3)
        {
            return [.. pts];
        }

        var farthestIdx = 0;
        var maxDist = -1f;
        for (var i = 1; i < pts.Count; ++i)
        {
            var d = DistanceXZ(pts[0], pts[i]);
            if (d > maxDist)
            {
                maxDist = d;
                farthestIdx = i;
            }
        }

        if (farthestIdx <= 0 || farthestIdx >= pts.Count - 1)
        {
            return RamerDouglasPeucker(pts, tolerance);
        }

        var firstHalf = RamerDouglasPeucker(pts.GetRange(0, farthestIdx + 1), tolerance);
        var secondSlice = new List<Vector3>(pts.Count - farthestIdx + 1);
        for (var i = farthestIdx; i < pts.Count; ++i)
        {
            secondSlice.Add(pts[i]);
        }

        secondSlice.Add(pts[0]);
        var secondHalf = RamerDouglasPeucker(secondSlice, tolerance);

        var merged = new List<Vector3>(firstHalf.Count + secondHalf.Count);
        merged.AddRange(firstHalf);
        for (var i = 1; i < secondHalf.Count - 1; ++i)
        {
            merged.Add(secondHalf[i]);
        }

        return merged;
    }

    private static List<Vector3> RamerDouglasPeucker(List<Vector3> pts, float tolerance)
    {
        if (pts.Count < 3)
        {
            return [.. pts];
        }

        var maxDist = 0f;
        var splitIdx = 0;
        var start = pts[0];
        var end = pts[^1];
        for (var i = 1; i < pts.Count - 1; ++i)
        {
            var d = PerpendicularDistanceXZ(pts[i], start, end);
            if (d > maxDist)
            {
                maxDist = d;
                splitIdx = i;
            }
        }

        if (maxDist <= tolerance)
        {
            return [start, end];
        }

        var left = RamerDouglasPeucker(pts.GetRange(0, splitIdx + 1), tolerance);
        var right = RamerDouglasPeucker(pts.GetRange(splitIdx, pts.Count - splitIdx), tolerance);
        var result = new List<Vector3>(left.Count + right.Count - 1);
        result.AddRange(left);
        for (var i = 1; i < right.Count; ++i)
        {
            result.Add(right[i]);
        }

        return result;
    }

    private static float DistanceXZ(Vector3 a, Vector3 b)
    {
        var dx = a.X - b.X;
        var dz = a.Z - b.Z;
        return MathF.Sqrt(dx * dx + dz * dz);
    }

    private static float PerpendicularDistanceXZ(Vector3 p, Vector3 a, Vector3 b)
    {
        var dx = b.X - a.X;
        var dz = b.Z - a.Z;
        var lenSq = dx * dx + dz * dz;
        if (lenSq < 1e-8f)
        {
            return DistanceXZ(p, a);
        }

        var num = MathF.Abs(dz * p.X - dx * p.Z + b.X * a.Z - b.Z * a.X);
        return num / MathF.Sqrt(lenSq);
    }

    private static float SignedAreaXZ(WPos[] pts)
    {
        var area = 0f;
        for (var i = 0; i < pts.Length; ++i)
        {
            var a = pts[i];
            var b = pts[(i + 1) % pts.Length];
            area += a.X * b.Z - b.X * a.Z;
        }
        return 0.5f * area;
    }

    private void EnsureJoinedBounds()
    {
        if (!_boundsDirty)
        {
            return;
        }

        _boundsDirty = false;
        _joinedError = null;

        var unions = new List<Shape>();
        var diffs = new List<Shape>();
        foreach (var poly in _polygons)
        {
            if (poly.Vertices.Count < 3)
            {
                continue;
            }

            var arr = new WPos[poly.Vertices.Count];
            for (var i = 0; i < poly.Vertices.Count; ++i)
            {
                arr[i] = new(poly.Vertices[i].X, poly.Vertices[i].Z);
            }

            if (SignedAreaXZ(arr) > 0f)
            {
                Array.Reverse(arr);
            }

            var shape = new PolygonCustom(arr);
            if (poly.IsCutout)
            {
                diffs.Add(shape);
            }
            else
            {
                unions.Add(shape);
            }
        }

        if (unions.Count == 0)
        {
            _joinedBounds = null;
            return;
        }

        try
        {
            _joinedBounds = new([.. unions], diffs.Count > 0 ? [.. diffs] : null);
        }
        catch (Exception ex)
        {
            _joinedBounds = null;
            _joinedError = ex.Message;
        }
    }

    private string BuildArenaCode()
    {
        List<RecordedPolygon> validUnions = [];
        List<RecordedPolygon> validDiffs = [];
        var polyCount = _polygons.Count;
        for (var i = 0; i < polyCount; ++i)
        {
            var p = _polygons[i];
            if (p.Vertices.Count < 3)
            {
                continue;
            }

            (p.IsCutout ? validDiffs : validUnions).Add(p);
        }
        if (validUnions.Count == 0)
        {
            return BuildVerticesCode(ActivePolygon.Vertices);
        }

        var sb = new StringBuilder();
        if (validUnions.Count == 1 && validDiffs.Count == 0)
        {
            AppendVertexArray(sb, "vertices", validUnions[0].Vertices);
            sb.AppendLine("private static readonly ArenaBoundsCustom arena = new([new PolygonCustom(vertices)]);");
            return sb.ToString();
        }

        var unionNames = new List<string>(validUnions.Count);
        for (var i = 0; i < validUnions.Count; ++i)
        {
            var name = validUnions.Count == 1 ? "unionVertices" : $"unionVertices{i}";
            unionNames.Add($"new PolygonCustom({name})");
            AppendVertexArray(sb, name, validUnions[i].Vertices);
        }

        var diffNames = new List<string>(validDiffs.Count);
        for (var i = 0; i < validDiffs.Count; ++i)
        {
            var name = validDiffs.Count == 1 ? "cutoutVertices" : $"cutoutVertices{i}";
            diffNames.Add($"new PolygonCustom({name})");
            AppendVertexArray(sb, name, validDiffs[i].Vertices);
        }

        if (diffNames.Count == 0)
        {
            sb.AppendLine($"private static readonly ArenaBoundsCustom arena = new([{string.Join(", ", unionNames)}]);");
        }
        else
        {
            sb.AppendLine($"private static readonly ArenaBoundsCustom arena = new([{string.Join(", ", unionNames)}], [{string.Join(", ", diffNames)}]);");
        }

        return sb.ToString();
    }

    private string BuildVerticesCode(List<Vector3> verts)
    {
        var sb = new StringBuilder();
        AppendVertexArray(sb, "vertices", verts);
        return sb.ToString();
    }

    private string BuildJoinedContourCode(ArenaBoundsCustom bounds)
    {
        var sb = new StringBuilder();
        var partCount = bounds.Shape.Parts.Count;
        var unionExprs = new List<string>();
        var diffExprs = new List<string>();

        for (var pi = 0; pi < partCount; ++pi)
        {
            var part = bounds.Shape.Parts[pi];
            var extName = partCount == 1 ? "vertices" : $"vertices{pi}";
            AppendContourArray(sb, extName, bounds.Center, part.Exterior);
            unionExprs.Add($"new PolygonCustom({extName})");

            for (var hi = 0; hi < part.HoleStarts.Count; ++hi)
            {
                var holeName = partCount == 1 && part.HoleStarts.Count == 1 ? "holeVertices" : $"holeVertices{pi}_{hi}";
                AppendContourArray(sb, holeName, bounds.Center, part.Interior(hi));
                diffExprs.Add($"new PolygonCustom({holeName})");
            }
        }

        if (unionExprs.Count > 0)
        {
            if (diffExprs.Count == 0)
            {
                sb.AppendLine($"private static readonly ArenaBoundsCustom arena = new([{string.Join(", ", unionExprs)}]);");
            }
            else
            {
                sb.AppendLine($"private static readonly ArenaBoundsCustom arena = new([{string.Join(", ", unionExprs)}], [{string.Join(", ", diffExprs)}]);");
            }
        }

        return sb.ToString();
    }

    private void AppendVertexArray(StringBuilder sb, string name, List<Vector3> verts)
    {
        sb.AppendLine($"private static readonly WPos[] {name} =");
        sb.AppendLine("[");
        for (var i = 0; i < verts.Count; ++i)
        {
            var comma = i + 1 < verts.Count ? "," : "";
            sb.AppendLine($"    new({FormatCoord(verts[i].X)}, {FormatCoord(verts[i].Z)}){comma}");
        }
        sb.AppendLine("];");
    }

    private void AppendContourArray(StringBuilder sb, string name, WPos center, ReadOnlySpan<WDir> pts)
    {
        sb.AppendLine($"private static readonly WPos[] {name} =");
        sb.AppendLine("[");
        for (var i = 0; i < pts.Length; ++i)
        {
            var world = center + pts[i];
            var x = RoundValue(world.X);
            var z = RoundValue(world.Z);
            var comma = i + 1 < pts.Length ? "," : "";
            sb.AppendLine($"    new({FormatCoord(x)}, {FormatCoord(z)}){comma}");
        }
        sb.AppendLine("];");
    }

    private Vector3 RoundXZ(Vector3 pos) => new(RoundValue(pos.X), pos.Y, RoundValue(pos.Z));
    private float RoundValue(float v) => MathF.Round(v, _decimals);
    private string FormatCoord(float v) => RoundValue(v).ToString("0.###", CultureInfo.InvariantCulture) + "f";

    private void MarkDirty(string message)
    {
        _boundsDirty = true;
        _statusMessage = message;
    }
}
