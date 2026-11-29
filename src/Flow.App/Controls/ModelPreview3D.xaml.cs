using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using Flow.Core.Import;

namespace Flow.App.Controls;

/// <summary>
/// Natywny podgląd 3D w WPF (Viewport3D) dla siatek STL/3MF oraz ścieżek ekstrudowania z G-code.
/// </summary>
public partial class ModelPreview3D : UserControl
{
    private static readonly Color[] ToolPalette =
    [
        Color.FromRgb(56, 189, 248),  // cyan
        Color.FromRgb(251, 146, 60),  // orange
        Color.FromRgb(74, 222, 128),  // green
        Color.FromRgb(244, 114, 182), // pink
        Color.FromRgb(250, 204, 21),  // yellow
        Color.FromRgb(167, 139, 250), // purple
    ];

    private MeshData? _mesh;
    private ToolpathData? _toolpath;
    private IReadOnlyList<string?> _toolColors = [];
    private string _label = "";
    private decimal? _volumeCm3;

    // Kamera orbitalna (Z w górę)
    private Point3D _target = new(0, 0, 15);
    private double _distance = 180;
    private double _yawDeg = 42;
    private double _pitchDeg = 28;
    private Point3D _defaultTarget = new(0, 0, 15);
    private double _defaultDistance = 180;

    private Point _lastMouse;
    private bool _rotating;
    private bool _panning;

    public ModelPreview3D()
    {
        InitializeComponent();
        UpdateCamera();
    }

    public void Clear()
    {
        _mesh = null;
        _toolpath = null;
        _toolColors = [];
        _label = "";
        _volumeCm3 = null;
        ContentVisual.Content = null;
        GridVisual.Content = null;
        ModeCombo.Visibility = Visibility.Collapsed;
        EmptyOverlay.Visibility = Visibility.Visible;
        HintText.Visibility = Visibility.Collapsed;
        InfoText.Text = "Brak załadowanego modelu 3D";
    }

    public void Load(ImportResult result)
    {
        _mesh = result.Mesh;
        _toolpath = result.Toolpath is { TotalSegments: > 0 } ? result.Toolpath : null;
        _toolColors = result.Filaments.Select(f => f.ColorHex).ToList();
        _label = result.FileName;
        _volumeCm3 = result.ModelVolumeCm3;

        if (_mesh == null && _toolpath == null)
        {
            Clear();
            return;
        }

        EmptyOverlay.Visibility = Visibility.Collapsed;
        HintText.Visibility = Visibility.Visible;

        bool both = _mesh != null && _toolpath != null;
        ModeCombo.Visibility = both ? Visibility.Visible : Visibility.Collapsed;
        ModeCombo.SelectedIndex = _mesh != null ? 0 : 1;

        RenderCurrentMode();
    }

    private void ModeCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!IsLoaded) return;
        RenderCurrentMode();
    }

    private void RenderCurrentMode()
    {
        bool showMesh = _mesh != null && (ModeCombo.SelectedIndex == 0 || _toolpath == null);
        if (showMesh && _mesh != null)
            RenderMesh(_mesh);
        else if (_toolpath != null)
            RenderToolpath(_toolpath);
    }

    private void RenderMesh(MeshData mesh)
    {
        var pos = mesh.Positions;
        var idx = mesh.Indices;

        // Granice modelu
        double minX = double.MaxValue, minY = double.MaxValue, minZ = double.MaxValue;
        double maxX = double.MinValue, maxY = double.MinValue, maxZ = double.MinValue;
        for (int i = 0; i + 2 < pos.Length; i += 3)
        {
            double x = pos[i], y = pos[i + 1], z = pos[i + 2];
            if (x < minX) minX = x; if (x > maxX) maxX = x;
            if (y < minY) minY = y; if (y > maxY) maxY = y;
            if (z < minZ) minZ = z; if (z > maxZ) maxZ = z;
        }

        double cx = (minX + maxX) / 2.0;
        double cy = (minY + maxY) / 2.0;
        double sx = maxX - minX, sy = maxY - minY, sz = maxZ - minZ;

        var geom = new MeshGeometry3D();
        var positions = new Point3DCollection(pos.Length / 3);
        for (int i = 0; i + 2 < pos.Length; i += 3)
            positions.Add(new Point3D(pos[i] - cx, pos[i + 1] - cy, pos[i + 2] - minZ));
        positions.Freeze();
        geom.Positions = positions;

        var indices = new Int32Collection(idx.Length);
        for (int i = 0; i < idx.Length; i++) indices.Add(idx[i]);
        indices.Freeze();
        geom.TriangleIndices = indices;
        geom.Freeze();

        var color = Color.FromRgb(209, 213, 219); // #D1D5DB — bez przepalenia bieli
        var matGroup = new MaterialGroup();
        matGroup.Children.Add(new DiffuseMaterial(new SolidColorBrush(color)));
        matGroup.Children.Add(new SpecularMaterial(new SolidColorBrush(Color.FromArgb(42, 255, 255, 255)), 18));
        matGroup.Freeze();

        var backMat = new DiffuseMaterial(new SolidColorBrush(Color.FromRgb(120, 125, 135)));
        backMat.Freeze();

        var model = new GeometryModel3D(geom, matGroup) { BackMaterial = backMat };
        model.Freeze();
        ContentVisual.Content = model;

        BuildFloorGrid(Math.Max(Math.Max(sx, sy), 60));
        FitCamera(sx, sy, sz);

        var volStr = _volumeCm3 is > 0 ? $"  •  {_volumeCm3:0.#} cm³" : "";
        InfoText.Text = $"{_label}  •  {sx:0.#} × {sy:0.#} × {sz:0.#} mm  •  {mesh.TriangleCount:N0} trójk.{volStr}";
    }

    private void RenderToolpath(ToolpathData tp)
    {
        double minX = double.MaxValue, minY = double.MaxValue, minZ = double.MaxValue;
        double maxX = double.MinValue, maxY = double.MinValue, maxZ = double.MinValue;
        foreach (var arr in tp.SegmentsByTool.Values)
        {
            for (int i = 0; i + 5 < arr.Length; i += 6)
            {
                UpdateBounds(arr[i], arr[i + 1], arr[i + 2]);
                UpdateBounds(arr[i + 3], arr[i + 4], arr[i + 5]);
            }
        }
        void UpdateBounds(double x, double y, double z)
        {
            if (x < minX) minX = x; if (x > maxX) maxX = x;
            if (y < minY) minY = y; if (y > maxY) maxY = y;
            if (z < minZ) minZ = z; if (z > maxZ) maxZ = z;
        }
        if (minX > maxX) { Clear(); return; }

        double cx = (minX + maxX) / 2.0;
        double cy = (minY + maxY) / 2.0;
        double sx = maxX - minX, sy = maxY - minY, sz = maxZ - minZ;

        // Szerokość wstążki dopasowana do skali, by ścieżki były wyraźne
        double halfW = Math.Clamp(Math.Max(sx, sy) * 0.0025, 0.18, 0.6);
        double halfH = Math.Clamp(tp.LayerHeight * 0.45, 0.08, 0.35);

        var group = new Model3DGroup();
        int toolIdx = 0;
        foreach (var (tool, arr) in tp.SegmentsByTool.OrderBy(kv => kv.Key))
        {
            int segCount = arr.Length / 6;
            if (segCount == 0) continue;

            // Każdy odcinek to 2 krzyżujące się wstążki (pozioma + pionowa = 4 trójkąty), czytelne z każdego kąta
            var positions = new Point3DCollection(segCount * 8);
            var indices = new Int32Collection(segCount * 12);

            for (int s = 0; s < segCount; s++)
            {
                int o = s * 6;
                double x1 = arr[o] - cx, y1 = arr[o + 1] - cy, z1 = arr[o + 2] - minZ;
                double x2 = arr[o + 3] - cx, y2 = arr[o + 4] - cy, z2 = arr[o + 5] - minZ;
                double dx = x2 - x1, dy = y2 - y1;
                double len = Math.Sqrt(dx * dx + dy * dy);
                if (len < 1e-5) continue;

                double nx = -dy / len * halfW;
                double ny = dx / len * halfW;
                int b = positions.Count;

                // Wstążka pozioma
                positions.Add(new Point3D(x1 - nx, y1 - ny, z1));
                positions.Add(new Point3D(x1 + nx, y1 + ny, z1));
                positions.Add(new Point3D(x2 + nx, y2 + ny, z2));
                positions.Add(new Point3D(x2 - nx, y2 - ny, z2));
                indices.Add(b); indices.Add(b + 1); indices.Add(b + 2);
                indices.Add(b); indices.Add(b + 2); indices.Add(b + 3);

                // Wstążka pionowa
                positions.Add(new Point3D(x1, y1, z1 - halfH));
                positions.Add(new Point3D(x1, y1, z1 + halfH));
                positions.Add(new Point3D(x2, y2, z2 + halfH));
                positions.Add(new Point3D(x2, y2, z2 - halfH));
                indices.Add(b + 4); indices.Add(b + 5); indices.Add(b + 6);
                indices.Add(b + 4); indices.Add(b + 6); indices.Add(b + 7);
            }

            positions.Freeze();
            indices.Freeze();
            var geom = new MeshGeometry3D { Positions = positions, TriangleIndices = indices };
            geom.Freeze();

            Color col = Color.FromRgb(209, 213, 219);
            var mat = new DiffuseMaterial(new SolidColorBrush(col));
            mat.Freeze();
            var gm = new GeometryModel3D(geom, mat) { BackMaterial = mat };
            gm.Freeze();
            group.Children.Add(gm);
            toolIdx++;
        }

        group.Freeze();
        ContentVisual.Content = group;

        BuildFloorGrid(Math.Max(Math.Max(sx, sy), 60));
        FitCamera(sx, sy, sz);

        InfoText.Text = $"{_label}  •  {sx:0.#} × {sy:0.#} × {sz:0.#} mm  •  {tp.TotalSegments:N0} odcinków (G-code)";
    }

    private void BuildFloorGrid(double span)
    {
        double half = Math.Ceiling(span * 0.75 / 10.0) * 10.0;
        double step = half > 150 ? 25.0 : 10.0;
        double lineW = Math.Max(0.25, half * 0.003);

        var positions = new Point3DCollection();
        var indices = new Int32Collection();

        void AddLine(double x1, double y1, double x2, double y2)
        {
            double dx = x2 - x1, dy = y2 - y1;
            double len = Math.Sqrt(dx * dx + dy * dy);
            if (len < 1e-6) return;
            double nx = -dy / len * lineW, ny = dx / len * lineW;
            int b = positions.Count;
            positions.Add(new Point3D(x1 - nx, y1 - ny, -0.05));
            positions.Add(new Point3D(x1 + nx, y1 + ny, -0.05));
            positions.Add(new Point3D(x2 + nx, y2 + ny, -0.05));
            positions.Add(new Point3D(x2 - nx, y2 - ny, -0.05));
            indices.Add(b); indices.Add(b + 1); indices.Add(b + 2);
            indices.Add(b); indices.Add(b + 2); indices.Add(b + 3);
        }

        for (double p = -half; p <= half + 0.001; p += step)
        {
            AddLine(p, -half, p, half);
            AddLine(-half, p, half, p);
        }

        positions.Freeze();
        indices.Freeze();
        var geom = new MeshGeometry3D { Positions = positions, TriangleIndices = indices };
        geom.Freeze();
        var mat = new EmissiveMaterial(new SolidColorBrush(Color.FromRgb(32, 34, 40)));
        mat.Freeze();
        var model = new GeometryModel3D(geom, mat) { BackMaterial = mat };
        model.Freeze();
        GridVisual.Content = model;
    }

    private void FitCamera(double sx, double sy, double sz)
    {
        double radius = Math.Max(Math.Sqrt(sx * sx + sy * sy + sz * sz) / 2.0, 10.0);
        _defaultTarget = new Point3D(0, 0, sz / 2.0);
        _defaultDistance = radius * 2.7;
        ResetCamera();
    }

    private void ResetCamera()
    {
        _target = _defaultTarget;
        _distance = _defaultDistance;
        _yawDeg = 42;
        _pitchDeg = 28;
        UpdateCamera();
    }

    private void UpdateCamera()
    {
        double yaw = _yawDeg * Math.PI / 180.0;
        double pitch = _pitchDeg * Math.PI / 180.0;
        double cosP = Math.Cos(pitch);
        var offset = new Vector3D(
            _distance * cosP * Math.Cos(yaw),
            _distance * cosP * Math.Sin(yaw),
            _distance * Math.Sin(pitch));
        Camera.Position = _target + offset;
        Camera.LookDirection = -offset;
    }

    private void ResetCamera_Click(object sender, RoutedEventArgs e) => ResetCamera();

    private void Viewport_MouseDown(object sender, MouseButtonEventArgs e)
    {
        _lastMouse = e.GetPosition(Viewport);
        if (e.ChangedButton == MouseButton.Left) _rotating = true;
        else if (e.ChangedButton is MouseButton.Right or MouseButton.Middle) _panning = true;
        if (_rotating || _panning) Viewport.CaptureMouse();
    }

    private void Viewport_MouseMove(object sender, MouseEventArgs e)
    {
        if (!_rotating && !_panning) return;
        var pos = e.GetPosition(Viewport);
        var dx = pos.X - _lastMouse.X;
        var dy = pos.Y - _lastMouse.Y;
        _lastMouse = pos;

        if (_rotating)
        {
            _yawDeg -= dx * 0.55;
            _pitchDeg = Math.Clamp(_pitchDeg + dy * 0.45, -85, 85);
            UpdateCamera();
        }
        else if (_panning)
        {
            var look = Camera.LookDirection;
            look.Normalize();
            var right = Vector3D.CrossProduct(look, new Vector3D(0, 0, 1));
            if (right.Length > 1e-6) right.Normalize();
            var up = Vector3D.CrossProduct(right, look);
            double scale = _distance * 0.0016;
            _target -= right * (dx * scale);
            _target += up * (dy * scale);
            UpdateCamera();
        }
    }

    private void Viewport_MouseUp(object sender, MouseButtonEventArgs e)
    {
        _rotating = false;
        _panning = false;
        if (Viewport.IsMouseCaptured) Viewport.ReleaseMouseCapture();
    }

    private void Viewport_MouseWheel(object sender, MouseWheelEventArgs e)
    {
        double factor = e.Delta > 0 ? 0.87 : 1.15;
        _distance = Math.Clamp(_distance * factor, 5, 4000);
        UpdateCamera();
        e.Handled = true;
    }

    private static Color? TryParseColor(string? hex)
    {
        if (string.IsNullOrWhiteSpace(hex)) return null;
        try
        {
            if (!hex.StartsWith('#')) hex = "#" + hex;
            var c = (Color)ColorConverter.ConvertFromString(hex);
            // Bardzo ciemne kolory lekko rozjaśniamy, by było widać cieniowanie na ciemnym tle
            if (c.R < 35 && c.G < 35 && c.B < 35)
                c = Color.FromRgb((byte)(c.R + 40), (byte)(c.G + 44), (byte)(c.B + 52));
            return c;
        }
        catch { return null; }
    }
}
