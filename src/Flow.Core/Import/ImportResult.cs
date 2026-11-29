namespace Flow.Core.Import;

public sealed class ImportedFilament
{
    /// <summary>Indeks ekstrudera / slotu (0-based).</summary>
    public int Index { get; set; }
    public string? MaterialType { get; set; }
    public string? ColorHex { get; set; }
    public decimal Grams { get; set; }
    public decimal LengthMm { get; set; }
}

/// <summary>Siatka trójkątów (współrzędne drukarki, Z w górę, mm).</summary>
public sealed class MeshData
{
    /// <summary>x,y,z kolejnych wierzchołków.</summary>
    public required float[] Positions { get; init; }
    /// <summary>Po 3 indeksy na trójkąt.</summary>
    public required int[] Indices { get; init; }
    public int TriangleCount => Indices.Length / 3;
}

/// <summary>Ścieżki ekstrudowania z G-code, pogrupowane per narzędzie (filament).</summary>
public sealed class ToolpathData
{
    /// <summary>Klucz: numer narzędzia; wartość: x1,y1,z1,x2,y2,z2 dla każdego odcinka.</summary>
    public Dictionary<int, float[]> SegmentsByTool { get; init; } = [];
    public int TotalSegments { get; init; }
    public int OriginalSegments { get; init; }
    public float LayerHeight { get; init; } = 0.2f;
}

public sealed class ImportResult
{
    public required string FileName { get; init; }
    /// <summary>"gcode", "3mf", "stl".</summary>
    public required string Kind { get; init; }
    public string? SlicerName { get; set; }
    public decimal? PrintTimeMinutes { get; set; }
    public List<ImportedFilament> Filaments { get; set; } = [];
    public int PlateCount { get; set; }
    public decimal? ModelVolumeCm3 { get; set; }
    public MeshData? Mesh { get; set; }
    public ToolpathData? Toolpath { get; set; }
    public List<string> Warnings { get; } = [];

    public bool HasSliceData => PrintTimeMinutes is > 0 || Filaments.Any(f => f.Grams > 0);
    public decimal TotalGrams => Filaments.Sum(f => f.Grams);
}
