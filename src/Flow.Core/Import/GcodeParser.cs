using System.Globalization;
using System.Text.RegularExpressions;
using Flow.Core.Materials;

namespace Flow.Core.Import;

/// <summary>
/// Odczyt G-code z popularnych slicerów: PrusaSlicer / SuperSlicer, OrcaSlicer,
/// Bambu Studio, Cura, Simplify3D. Czyta czas, zużycie filamentu (g / mm),
/// typy i kolory materiałów oraz ścieżki do podglądu 3D.
/// </summary>
public static partial class GcodeParser
{
    public const int MaxPreviewSegments = 250_000;
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    public static ImportResult Parse(string path, bool buildToolpath = true)
    {
        using var reader = new StreamReader(path);
        return Parse(reader, Path.GetFileName(path), buildToolpath);
    }

    public static ImportResult Parse(TextReader reader, string fileName, bool buildToolpath = true)
    {
        var result = new ImportResult { FileName = fileName, Kind = "gcode", PlateCount = 1 };
        var meta = new GcodeMetadata();
        var path = buildToolpath ? new ToolpathBuilder() : null;

        string? line;
        int lineNo = 0;
        while ((line = reader.ReadLine()) != null)
        {
            lineNo++;
            var span = line.AsSpan().TrimStart();
            if (span.IsEmpty) continue;

            int commentIdx = span.IndexOf(';');
            if (commentIdx >= 0)
            {
                var comment = span[(commentIdx + 1)..].Trim();
                if (!comment.IsEmpty) meta.ReadComment(comment.ToString(), lineNo);
                span = span[..commentIdx].TrimEnd();
                if (span.IsEmpty) continue;
            }
            path?.ProcessCommand(span);
        }

        meta.ApplyTo(result);
        if (path != null)
        {
            result.Toolpath = path.Build();
            if (result.Toolpath.TotalSegments < result.Toolpath.OriginalSegments)
                result.Warnings.Add($"Podgląd uproszczony: {result.Toolpath.TotalSegments:N0} z {result.Toolpath.OriginalSegments:N0} odcinków.");
        }
        if (!result.HasSliceData)
            result.Warnings.Add("Nie znaleziono w pliku czasu druku ani zużycia filamentu – uzupełnij dane ręcznie.");
        return result;
    }

    // ------------------------------------------------------------------
    // Metadane z komentarzy
    // ------------------------------------------------------------------
    private sealed class GcodeMetadata
    {
        public string? Slicer;
        public decimal? TimeSeconds;
        public decimal? TimeSecondsSecondary;
        public List<decimal>? GramsPerFilament;
        public decimal? TotalGrams;
        public List<decimal>? MmPerFilament;
        public List<decimal>? MetersPerFilament;
        public List<string>? Types;
        public List<string>? Colors;
        public List<decimal>? Densities;
        public List<decimal>? Diameters;

        public void ReadComment(string c, int lineNo)
        {
            var lower = c.ToLowerInvariant();

            if (Slicer == null && lineNo <= 20)
            {
                if (lower.Contains("bambustudio") || lower.Contains("bambu studio")) Slicer = "Bambu Studio";
                else if (lower.Contains("orcaslicer")) Slicer = "OrcaSlicer";
                else if (lower.Contains("prusaslicer")) Slicer = "PrusaSlicer";
                else if (lower.Contains("superslicer")) Slicer = "SuperSlicer";
                else if (lower.Contains("cura")) Slicer = "Cura";
                else if (lower.Contains("simplify3d")) Slicer = "Simplify3D";
                else if (lower.Contains("ideamaker")) Slicer = "ideaMaker";
            }

            // --- Czas ---
            if (lower.StartsWith("estimated printing time (normal mode)"))
            {
                TimeSeconds ??= ParseDuration(ValueAfterSeparator(c));
            }
            else if (lower.Contains("total estimated time"))
            {
                // Bambu: "model printing time: 1h 2m; total estimated time: 1h 10m 5s"
                int idx = lower.IndexOf("total estimated time", StringComparison.Ordinal);
                var rest = c[(idx + "total estimated time".Length)..].TrimStart(' ', ':', '=');
                TimeSeconds = ParseDuration(rest) ?? TimeSeconds;
            }
            else if (lower.StartsWith("time:") && Slicer is null or "Cura")
            {
                if (decimal.TryParse(c[5..].Trim(), NumberStyles.Float, Inv, out var sec)) TimeSeconds ??= sec;
            }
            else if (lower.StartsWith("print time:") || lower.StartsWith("estimated print time"))
            {
                TimeSecondsSecondary ??= ParseDuration(ValueAfterSeparator(c));
            }
            else if (lower.StartsWith("build time:") || lower.StartsWith("build time"))
            {
                TimeSecondsSecondary ??= ParseDuration(ValueAfterSeparator(c));
            }

            // --- Masa ---
            else if (lower.StartsWith("filament used [g]"))
            {
                GramsPerFilament = ParseNumberList(ValueAfterSeparator(c));
            }
            else if (lower.StartsWith("total filament weight [g]") || lower.StartsWith("total filament used [g]"))
            {
                var list = ParseNumberList(ValueAfterSeparator(c));
                if (list.Count > 1) GramsPerFilament ??= list;
                if (list.Count > 0) TotalGrams = list.Sum();
            }
            else if (lower.StartsWith("plastic weight:"))
            {
                var list = ParseNumberList(ValueAfterSeparator(c).Replace("g", " "));
                if (list.Count > 0) TotalGrams ??= list[0];
            }

            // --- Długość ---
            else if (lower.StartsWith("filament used [mm]"))
            {
                MmPerFilament = ParseNumberList(ValueAfterSeparator(c));
            }
            else if (lower.StartsWith("total filament length [mm]"))
            {
                var list = ParseNumberList(ValueAfterSeparator(c));
                if (list.Count > 0) MmPerFilament ??= list;
            }
            else if (lower.StartsWith("filament used:") && lower.Contains('m'))
            {
                // Cura: ";Filament used: 1.234m, 0.5m"
                MetersPerFilament = ParseNumberList(ValueAfterSeparator(c).Replace("m", " "));
            }

            // --- Konfiguracja filamentu ---
            else if (lower.StartsWith("filament_type =") || lower.StartsWith("filament_type="))
            {
                Types = SplitList(ValueAfterSeparator(c));
            }
            else if (lower.StartsWith("filament_colour =") || lower.StartsWith("filament_colour=") ||
                     lower.StartsWith("filament_color =") || lower.StartsWith("filament_color="))
            {
                Colors = SplitList(ValueAfterSeparator(c));
            }
            else if (lower.StartsWith("filament_density =") || lower.StartsWith("filament_density="))
            {
                Densities = ParseNumberList(ValueAfterSeparator(c));
            }
            else if (lower.StartsWith("filament_diameter =") || lower.StartsWith("filament_diameter="))
            {
                Diameters = ParseNumberList(ValueAfterSeparator(c));
            }
        }

        public void ApplyTo(ImportResult r)
        {
            r.SlicerName = Slicer;
            var seconds = TimeSeconds ?? TimeSecondsSecondary;
            if (seconds is > 0) r.PrintTimeMinutes = Math.Round(seconds.Value / 60m, 2);

            int count = new[] { GramsPerFilament?.Count ?? 0, MmPerFilament?.Count ?? 0, MetersPerFilament?.Count ?? 0 }.Max();
            if (count == 0 && TotalGrams is > 0) count = 1;

            for (int i = 0; i < count; i++)
            {
                var f = new ImportedFilament
                {
                    Index = i,
                    MaterialType = At(Types, i),
                    ColorHex = NormalizeColor(At(Colors, i)),
                };
                decimal mm = AtNum(MmPerFilament, i) ?? (AtNum(MetersPerFilament, i) * 1000m) ?? 0m;
                f.LengthMm = mm;

                decimal? grams = AtNum(GramsPerFilament, i);
                if ((grams ?? 0m) == 0m && mm > 0)
                {
                    decimal density = AtNum(Densities, i) ?? 0m;
                    if (density <= 0) density = MaterialTypes.DensityFor(f.MaterialType);
                    decimal diameter = AtNum(Diameters, i) ?? 0m;
                    if (diameter <= 0) diameter = 1.75m;
                    grams = LengthToGrams(mm, diameter, density);
                }
                if ((grams ?? 0m) == 0m && count == 1 && TotalGrams is > 0) grams = TotalGrams;
                f.Grams = Math.Round(grams ?? 0m, 2);
                r.Filaments.Add(f);
            }

            // Bambu / Orca zapisują wszystkie sloty AMS – zostaw tylko faktycznie używane.
            if (r.Filaments.Count > 1)
            {
                var used = r.Filaments.Where(f => f.Grams > 0 || f.LengthMm > 0).ToList();
                if (used.Count > 0) r.Filaments = used;
            }
        }

        private static string? At(List<string>? list, int i) => list != null && i < list.Count ? list[i] : null;
        private static decimal? AtNum(List<decimal>? list, int i) => list != null && i < list.Count ? list[i] : null;
    }

    public static decimal LengthToGrams(decimal lengthMm, decimal diameterMm, decimal densityGcm3)
    {
        var r = (double)diameterMm / 2.0;
        var volumeMm3 = Math.PI * r * r * (double)lengthMm;
        return (decimal)(volumeMm3 / 1000.0) * densityGcm3;
    }

    private static string ValueAfterSeparator(string c)
    {
        int eq = c.IndexOf('=');
        int colon = c.IndexOf(':');
        int idx = eq >= 0 && (colon < 0 || eq < colon) ? eq : colon;
        return idx >= 0 ? c[(idx + 1)..].Trim() : c;
    }

    private static List<string> SplitList(string value) =>
        value.Split([';', ','], StringSplitOptions.TrimEntries).Select(s => s.Trim('"')).ToList();

    private static List<decimal> ParseNumberList(string value)
    {
        var list = new List<decimal>();
        foreach (var part in value.Split([',', ';', ' '], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            if (decimal.TryParse(part, NumberStyles.Float, Inv, out var d)) list.Add(d);
        return list;
    }

    public static string? NormalizeColor(string? c)
    {
        if (string.IsNullOrWhiteSpace(c)) return null;
        c = c.Trim().Trim('"');
        if (!c.StartsWith('#')) c = "#" + c;
        if (c.Length == 9) c = c[..7]; // #RRGGBBAA → #RRGGBB
        return HexColor().IsMatch(c) ? c.ToUpperInvariant() : null;
    }

    [GeneratedRegex("^#[0-9A-Fa-f]{6}$")]
    private static partial Regex HexColor();

    [GeneratedRegex(@"(\d+(?:\.\d+)?)\s*(days?|d|hours?|h|minutes?|min|m|seconds?|sec|s)\b", RegexOptions.IgnoreCase)]
    private static partial Regex DurationPart();

    /// <summary>Parsuje "1d 2h 3m 4s", "2 hours 5 minutes", "01:02:03" lub liczbę sekund.</summary>
    public static decimal? ParseDuration(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;
        text = text.Trim();

        if (TimeSpan.TryParseExact(text, [@"h\:mm\:ss", @"hh\:mm\:ss", @"d\.hh\:mm\:ss"], Inv, out var ts))
            return (decimal)ts.TotalSeconds;

        decimal total = 0;
        bool any = false;
        foreach (Match m in DurationPart().Matches(text))
        {
            var v = decimal.Parse(m.Groups[1].Value, Inv);
            var unit = m.Groups[2].Value.ToLowerInvariant();
            total += unit[0] switch
            {
                'd' => v * 86400,
                'h' => v * 3600,
                'm' => v * 60,
                _ => v
            };
            any = true;
        }
        if (any) return total;
        return decimal.TryParse(text, NumberStyles.Float, Inv, out var sec) ? sec : null;
    }

    // ------------------------------------------------------------------
    // Ścieżki ruchu (podgląd 3D)
    // ------------------------------------------------------------------
    private sealed class ToolpathBuilder
    {
        private double _x, _y, _z, _e;
        private bool _absXyz = true, _absE = true;
        private int _tool;
        private readonly Dictionary<int, List<float>> _segments = [];
        private int _count;
        private readonly Dictionary<float, int> _zHistogram = [];

        public void ProcessCommand(ReadOnlySpan<char> cmd)
        {
            if (cmd.Length < 2) return;
            char c0 = char.ToUpperInvariant(cmd[0]);
            if (c0 == 'T')
            {
                if (int.TryParse(cmd[1..].Trim(), NumberStyles.Integer, Inv, out var t) && t < 1000) _tool = t;
                return;
            }
            if (c0 == 'M')
            {
                if (cmd.StartsWith("M82", StringComparison.OrdinalIgnoreCase)) _absE = true;
                else if (cmd.StartsWith("M83", StringComparison.OrdinalIgnoreCase)) _absE = false;
                return;
            }
            if (c0 != 'G') return;

            int code = ReadCode(cmd, out int afterCode);
            var args = cmd[afterCode..];
            switch (code)
            {
                case 90: _absXyz = true; _absE = true; return;
                case 91: _absXyz = false; _absE = false; return;
                case 92:
                    if (TryArg(args, 'E', out var e92)) _e = e92;
                    if (TryArg(args, 'X', out var x92)) _x = x92;
                    if (TryArg(args, 'Y', out var y92)) _y = y92;
                    if (TryArg(args, 'Z', out var z92)) _z = z92;
                    return;
                case 0:
                case 1:
                case 2:
                case 3:
                    Move(code, args);
                    return;
            }
        }

        private void Move(int code, ReadOnlySpan<char> args)
        {
            double nx = _x, ny = _y, nz = _z, ne = _e;
            bool hasE = false;
            if (TryArg(args, 'X', out var x)) nx = _absXyz ? x : _x + x;
            if (TryArg(args, 'Y', out var y)) ny = _absXyz ? y : _y + y;
            if (TryArg(args, 'Z', out var z)) nz = _absXyz ? z : _z + z;
            if (TryArg(args, 'E', out var e)) { ne = _absE ? e : _e + e; hasE = true; }

            bool extruding = hasE && ne - _e > 1e-6 && code != 0;
            bool movedXy = Math.Abs(nx - _x) > 1e-6 || Math.Abs(ny - _y) > 1e-6;

            if (extruding && movedXy)
            {
                bool isArc = false;
                double i = 0, j = 0;
                if (code is 2 or 3)
                {
                    bool hasI = TryArg(args, 'I', out i);
                    bool hasJ = TryArg(args, 'J', out j);
                    isArc = hasI || hasJ;
                }
                if (isArc) AddArc(nx, ny, nz, i, j, clockwise: code == 2);
                else AddSegment(_x, _y, _z, nx, ny, nz);
            }
            _x = nx; _y = ny; _z = nz; _e = ne;
        }

        private void AddArc(double ex, double ey, double ez, double i, double j, bool clockwise)
        {
            double cx = _x + i, cy = _y + j;
            double r = Math.Sqrt(i * i + j * j);
            double a0 = Math.Atan2(_y - cy, _x - cx);
            double a1 = Math.Atan2(ey - cy, ex - cx);
            double sweep = a1 - a0;
            if (clockwise && sweep >= 0) sweep -= 2 * Math.PI;
            if (!clockwise && sweep <= 0) sweep += 2 * Math.PI;
            int steps = Math.Clamp((int)(Math.Abs(sweep) * r / 1.0), 1, 64);
            double px = _x, py = _y, pz = _z;
            for (int s = 1; s <= steps; s++)
            {
                double t = (double)s / steps;
                double a = a0 + sweep * t;
                double qx = s == steps ? ex : cx + r * Math.Cos(a);
                double qy = s == steps ? ey : cy + r * Math.Sin(a);
                double qz = _z + (ez - _z) * t;
                AddSegment(px, py, pz, qx, qy, qz);
                px = qx; py = qy; pz = qz;
            }
        }

        private void AddSegment(double x1, double y1, double z1, double x2, double y2, double z2)
        {
            if (!_segments.TryGetValue(_tool, out var list))
                _segments[_tool] = list = new List<float>(4096);
            list.Add((float)x1); list.Add((float)y1); list.Add((float)z1);
            list.Add((float)x2); list.Add((float)y2); list.Add((float)z2);
            _count++;
            if (_count % 50 == 0)
            {
                var zr = (float)Math.Round(z2, 2);
                _zHistogram[zr] = _zHistogram.GetValueOrDefault(zr) + 1;
            }
        }

        public ToolpathData Build()
        {
            int stride = Math.Max(1, (int)Math.Ceiling(_count / (double)MaxPreviewSegments));
            var result = new Dictionary<int, float[]>();
            int kept = 0;
            foreach (var (tool, list) in _segments)
            {
                if (stride == 1)
                {
                    result[tool] = list.ToArray();
                    kept += list.Count / 6;
                    continue;
                }
                var reduced = new List<float>(list.Count / stride + 6);
                for (int s = 0; s < list.Count / 6; s += stride)
                {
                    for (int k = 0; k < 6; k++) reduced.Add(list[s * 6 + k]);
                }
                result[tool] = reduced.ToArray();
                kept += reduced.Count / 6;
            }

            // typowa wysokość warstwy = najczęstsza różnica między kolejnymi poziomami Z
            float layer = 0.2f;
            var zs = _zHistogram.Keys.OrderBy(z => z).ToList();
            if (zs.Count > 2)
            {
                var diffs = zs.Zip(zs.Skip(1), (a, b) => (float)Math.Round(b - a, 2)).Where(d => d is > 0.03f and < 1f).ToList();
                if (diffs.Count > 0) layer = diffs.GroupBy(d => d).OrderByDescending(g => g.Count()).First().Key;
            }

            return new ToolpathData { SegmentsByTool = result, TotalSegments = kept, OriginalSegments = _count, LayerHeight = layer };
        }

        private static int ReadCode(ReadOnlySpan<char> cmd, out int end)
        {
            int i = 1, code = 0;
            while (i < cmd.Length && char.IsAsciiDigit(cmd[i])) { code = code * 10 + (cmd[i] - '0'); i++; }
            // G1.1 itp. – ignorujemy część dziesiętną
            if (i < cmd.Length && cmd[i] == '.') { i++; while (i < cmd.Length && char.IsAsciiDigit(cmd[i])) i++; }
            end = i;
            return code;
        }

        private static bool TryArg(ReadOnlySpan<char> args, char letter, out double value)
        {
            for (int i = 0; i < args.Length; i++)
            {
                if (char.ToUpperInvariant(args[i]) != letter) continue;
                if (i > 0 && !char.IsWhiteSpace(args[i - 1])) continue;
                int start = i + 1, end = start;
                while (end < args.Length && !char.IsWhiteSpace(args[end])) end++;
                if (double.TryParse(args[start..end], NumberStyles.Float, Inv, out value)) return true;
            }
            value = 0;
            return false;
        }
    }
}
