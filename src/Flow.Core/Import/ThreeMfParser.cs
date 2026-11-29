using System.Globalization;
using System.IO.Compression;
using System.Xml;
using System.Xml.Linq;

namespace Flow.Core.Import;

/// <summary>
/// Odczyt plików 3MF: siatki modeli (do podglądu i objętości) oraz – w przypadku
/// plików pociętych w Bambu Studio / OrcaSlicer (.gcode.3mf) – czasu druku,
/// zużycia filamentów i ścieżek z osadzonego G-code.
/// </summary>
public static class ThreeMfParser
{
    public const int MaxTriangles = 2_000_000;
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    public static ImportResult Parse(string path)
    {
        using var fs = File.OpenRead(path);
        return Parse(fs, Path.GetFileName(path));
    }

    public static ImportResult Parse(Stream stream, string fileName)
    {
        var result = new ImportResult { FileName = fileName, Kind = "3mf" };
        using var zip = new ZipArchive(stream, ZipArchiveMode.Read);

        // 1) Dane z cięcia (Bambu Studio / OrcaSlicer)
        var sliceInfo = FindEntry(zip, "Metadata/slice_info.config");
        if (sliceInfo != null) ReadSliceInfo(sliceInfo, result);

        // 2) Osadzony G-code → ścieżki (i ewentualnie brakujące metadane)
        var gcodeEntries = zip.Entries
            .Where(e => e.FullName.StartsWith("Metadata/", StringComparison.OrdinalIgnoreCase) &&
                        e.FullName.EndsWith(".gcode", StringComparison.OrdinalIgnoreCase))
            .OrderBy(e => e.FullName, StringComparer.OrdinalIgnoreCase)
            .ToList();
        if (gcodeEntries.Count > 0)
        {
            using var reader = new StreamReader(gcodeEntries[0].Open());
            var g = GcodeParser.Parse(reader, gcodeEntries[0].Name, buildToolpath: true);
            result.Toolpath = g.Toolpath;
            result.SlicerName ??= g.SlicerName;
            if (!result.HasSliceData)
            {
                result.PrintTimeMinutes = g.PrintTimeMinutes;
                result.Filaments = g.Filaments;
            }
            if (gcodeEntries.Count > 1)
                result.Warnings.Add($"Plik zawiera {gcodeEntries.Count} płyt – podgląd pokazuje płytę 1, czas i materiał są zsumowane.");
        }

        // 3) Siatka modelu
        try
        {
            result.Mesh = ReadMesh(zip, out var volume, result.Warnings);
            if (result.Mesh != null) result.ModelVolumeCm3 = Math.Round((decimal)volume / 1000m, 2);
        }
        catch (Exception ex)
        {
            result.Warnings.Add("Nie udało się odczytać siatki modelu: " + ex.Message);
        }

        if (!result.HasSliceData)
            result.Warnings.Add("Plik 3MF nie zawiera danych z cięcia – wpisz czas druku i zużycie filamentu ręcznie " +
                                "(albo zaimportuj G-code / .gcode.3mf z Bambu Studio lub OrcaSlicer).");
        return result;
    }

    private static ZipArchiveEntry? FindEntry(ZipArchive zip, string name)
    {
        name = name.TrimStart('/');
        return zip.Entries.FirstOrDefault(e => string.Equals(e.FullName.TrimStart('/'), name, StringComparison.OrdinalIgnoreCase));
    }

    private static void ReadSliceInfo(ZipArchiveEntry entry, ImportResult result)
    {
        XDocument doc;
        using (var s = entry.Open()) doc = XDocument.Load(s);

        var header = doc.Root?.Element("header");
        var app = header?.Elements("header_item").FirstOrDefault(e => (string?)e.Attribute("key") == "X-BBL-Client-Type");
        result.SlicerName = app != null ? "Bambu Studio" : "Bambu Studio / OrcaSlicer";

        decimal totalSeconds = 0;
        var filaments = new Dictionary<int, ImportedFilament>();
        int plates = 0;
        foreach (var plate in doc.Root?.Elements("plate") ?? [])
        {
            string? Meta(string key) => plate.Elements("metadata").FirstOrDefault(m => (string?)m.Attribute("key") == key)?.Attribute("value")?.Value;
            decimal prediction = ParseDec(Meta("prediction"));
            var fils = plate.Elements("filament").ToList();
            if (prediction <= 0 && fils.Count == 0) continue;
            plates++;
            totalSeconds += prediction;
            foreach (var f in fils)
            {
                int id = (int)ParseDec((string?)f.Attribute("id"));
                if (!filaments.TryGetValue(id, out var imp))
                {
                    imp = new ImportedFilament
                    {
                        Index = Math.Max(0, id - 1),
                        MaterialType = (string?)f.Attribute("type"),
                        ColorHex = GcodeParser.NormalizeColor((string?)f.Attribute("color"))
                    };
                    filaments[id] = imp;
                }
                imp.Grams += ParseDec((string?)f.Attribute("used_g"));
                imp.LengthMm += ParseDec((string?)f.Attribute("used_m")) * 1000m;
            }
        }

        if (plates == 0) return;
        result.PlateCount = plates;
        if (totalSeconds > 0) result.PrintTimeMinutes = Math.Round(totalSeconds / 60m, 2);
        result.Filaments = filaments.Values.Where(f => f.Grams > 0 || f.LengthMm > 0).OrderBy(f => f.Index).ToList();
        foreach (var f in result.Filaments) f.Grams = Math.Round(f.Grams, 2);
    }

    private static decimal ParseDec(string? s) =>
        decimal.TryParse(s, NumberStyles.Float, Inv, out var d) ? d : 0m;

    // ------------------------------------------------------------------
    // Siatka
    // ------------------------------------------------------------------
    private sealed class ObjectDef
    {
        public List<float> Vertices { get; } = [];
        public List<int> Triangles { get; } = [];
        public List<(int ObjectId, string? Path, double[] Transform)> Components { get; } = [];
    }

    private sealed class ModelFile
    {
        public Dictionary<int, ObjectDef> Objects { get; } = [];
        public List<(int ObjectId, string? Path, double[] Transform)> BuildItems { get; } = [];
    }

    private static MeshData? ReadMesh(ZipArchive zip, out double volumeMm3, List<string> warnings)
    {
        volumeMm3 = 0;
        string rootPath = FindRootModelPath(zip);
        var cache = new Dictionary<string, ModelFile>(StringComparer.OrdinalIgnoreCase);

        ModelFile? Load(string p)
        {
            p = p.TrimStart('/');
            if (cache.TryGetValue(p, out var mf)) return mf;
            var entry = FindEntry(zip, p);
            if (entry == null) return null;
            using var s = entry.Open();
            mf = ReadModelFile(s);
            cache[p] = mf;
            return mf;
        }

        var root = Load(rootPath);
        if (root == null) return null;

        var positions = new List<float>();
        var indices = new List<int>();
        bool truncated = false;
        double volume = 0;

        void Emit(string path, int objectId, double[] transform, int depth)
        {
            if (depth > 16 || truncated) return;
            var model = Load(path);
            if (model == null || !model.Objects.TryGetValue(objectId, out var obj)) return;

            if (obj.Triangles.Count > 0)
            {
                if ((indices.Count + obj.Triangles.Count) / 3 > MaxTriangles) { truncated = true; return; }
                int baseIndex = positions.Count / 3;
                var v = obj.Vertices;
                for (int i = 0; i < v.Count; i += 3)
                {
                    Transform(transform, v[i], v[i + 1], v[i + 2], out var x, out var y, out var z);
                    positions.Add((float)x); positions.Add((float)y); positions.Add((float)z);
                }
                var t = obj.Triangles;
                for (int i = 0; i + 2 < t.Count; i += 3)
                {
                    int a = t[i], b = t[i + 1], c = t[i + 2];
                    if (a * 3 + 2 >= v.Count || b * 3 + 2 >= v.Count || c * 3 + 2 >= v.Count) continue;
                    indices.Add(baseIndex + a); indices.Add(baseIndex + b); indices.Add(baseIndex + c);
                    volume += SignedVolume(positions, baseIndex + a, baseIndex + b, baseIndex + c);
                }
            }
            foreach (var comp in obj.Components)
                Emit(comp.Path ?? path, comp.ObjectId, Multiply(comp.Transform, transform), depth + 1);
        }

        var items = root.BuildItems.Count > 0
            ? root.BuildItems
            : root.Objects.Keys.Select(id => (ObjectId: id, Path: (string?)null, Transform: Identity())).ToList();
        foreach (var item in items)
            Emit(item.Path ?? rootPath, item.ObjectId, item.Transform, 0);

        if (truncated) warnings.Add($"Model ma ponad {MaxTriangles:N0} trójkątów – podgląd jest niepełny.");
        if (indices.Count == 0) return null;
        volumeMm3 = Math.Abs(volume);
        return new MeshData { Positions = positions.ToArray(), Indices = indices.ToArray() };
    }

    private static string FindRootModelPath(ZipArchive zip)
    {
        var rels = FindEntry(zip, "_rels/.rels");
        if (rels != null)
        {
            try
            {
                using var s = rels.Open();
                var doc = XDocument.Load(s);
                var target = doc.Descendants()
                    .Where(e => e.Name.LocalName == "Relationship")
                    .FirstOrDefault(e => ((string?)e.Attribute("Type") ?? "").EndsWith("/3dmodel", StringComparison.OrdinalIgnoreCase))
                    ?.Attribute("Target")?.Value;
                if (!string.IsNullOrEmpty(target)) return target.TrimStart('/');
            }
            catch { /* fallback poniżej */ }
        }
        return "3D/3dmodel.model";
    }

    private static ModelFile ReadModelFile(Stream s)
    {
        var mf = new ModelFile();
        using var reader = XmlReader.Create(s, new XmlReaderSettings { IgnoreComments = true, IgnoreWhitespace = true, DtdProcessing = DtdProcessing.Ignore });
        ObjectDef? current = null;
        int currentId = 0;
        bool inBuild = false;

        while (reader.Read())
        {
            if (reader.NodeType == XmlNodeType.Element)
            {
                switch (reader.LocalName)
                {
                    case "object":
                        currentId = (int)ParseDec(reader.GetAttribute("id"));
                        current = new ObjectDef();
                        mf.Objects[currentId] = current;
                        break;
                    case "vertex" when current != null:
                        current.Vertices.Add(ParseFloat(reader.GetAttribute("x")));
                        current.Vertices.Add(ParseFloat(reader.GetAttribute("y")));
                        current.Vertices.Add(ParseFloat(reader.GetAttribute("z")));
                        break;
                    case "triangle" when current != null:
                        current.Triangles.Add(ParseInt(reader.GetAttribute("v1")));
                        current.Triangles.Add(ParseInt(reader.GetAttribute("v2")));
                        current.Triangles.Add(ParseInt(reader.GetAttribute("v3")));
                        break;
                    case "component" when current != null:
                        current.Components.Add(((int)ParseDec(reader.GetAttribute("objectid")), GetPathAttribute(reader),
                            ParseTransform(reader.GetAttribute("transform"))));
                        break;
                    case "build":
                        inBuild = true;
                        break;
                    case "item" when inBuild:
                        if (reader.GetAttribute("printable") == "0") break;
                        mf.BuildItems.Add(((int)ParseDec(reader.GetAttribute("objectid")), GetPathAttribute(reader),
                            ParseTransform(reader.GetAttribute("transform"))));
                        break;
                }
            }
            else if (reader.NodeType == XmlNodeType.EndElement)
            {
                if (reader.LocalName == "object") current = null;
                else if (reader.LocalName == "build") inBuild = false;
            }
        }
        return mf;
    }

    private static string? GetPathAttribute(XmlReader reader)
    {
        if (!reader.HasAttributes) return null;
        for (int i = 0; i < reader.AttributeCount; i++)
        {
            reader.MoveToAttribute(i);
            if (reader.LocalName == "path" && !string.IsNullOrEmpty(reader.Value))
            {
                var v = reader.Value;
                reader.MoveToElement();
                return v;
            }
        }
        reader.MoveToElement();
        return null;
    }

    private static float ParseFloat(string? s) => float.TryParse(s, NumberStyles.Float, Inv, out var f) ? f : 0f;
    private static int ParseInt(string? s) => int.TryParse(s, NumberStyles.Integer, Inv, out var i) ? i : 0;

    // Macierz 3MF: 12 liczb "m00 m01 m02 m10 m11 m12 m20 m21 m22 m30 m31 m32" (wektor wierszowy).
    private static double[] Identity() => [1, 0, 0, 0, 1, 0, 0, 0, 1, 0, 0, 0];

    private static double[] ParseTransform(string? s)
    {
        if (string.IsNullOrWhiteSpace(s)) return Identity();
        var parts = s.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length != 12) return Identity();
        var m = new double[12];
        for (int i = 0; i < 12; i++)
            m[i] = double.TryParse(parts[i], NumberStyles.Float, Inv, out var d) ? d : 0;
        return m;
    }

    private static void Transform(double[] m, double x, double y, double z, out double ox, out double oy, out double oz)
    {
        ox = x * m[0] + y * m[3] + z * m[6] + m[9];
        oy = x * m[1] + y * m[4] + z * m[7] + m[10];
        oz = x * m[2] + y * m[5] + z * m[8] + m[11];
    }

    /// <summary>Złożenie: najpierw <paramref name="a"/>, potem <paramref name="b"/>.</summary>
    private static double[] Multiply(double[] a, double[] b)
    {
        var r = new double[12];
        for (int row = 0; row < 3; row++)
            for (int col = 0; col < 3; col++)
                r[row * 3 + col] = a[row * 3] * b[col] + a[row * 3 + 1] * b[3 + col] + a[row * 3 + 2] * b[6 + col];
        for (int col = 0; col < 3; col++)
            r[9 + col] = a[9] * b[col] + a[10] * b[3 + col] + a[11] * b[6 + col] + b[9 + col];
        return r;
    }

    internal static double SignedVolume(List<float> p, int a, int b, int c)
    {
        double ax = p[a * 3], ay = p[a * 3 + 1], az = p[a * 3 + 2];
        double bx = p[b * 3], by = p[b * 3 + 1], bz = p[b * 3 + 2];
        double cx = p[c * 3], cy = p[c * 3 + 1], cz = p[c * 3 + 2];
        return (ax * (by * cz - bz * cy) - ay * (bx * cz - bz * cx) + az * (bx * cy - by * cx)) / 6.0;
    }
}
