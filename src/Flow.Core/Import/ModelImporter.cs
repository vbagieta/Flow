namespace Flow.Core.Import;

public static class ModelImporter
{
    public const string FileDialogFilter =
        "Pliki druku 3D (*.gcode;*.gco;*.g;*.3mf;*.stl)|*.gcode;*.gco;*.g;*.3mf;*.stl|" +
        "G-code (*.gcode;*.gco;*.g)|*.gcode;*.gco;*.g|3MF (*.3mf)|*.3mf|STL (*.stl)|*.stl|Wszystkie pliki|*.*";

    public static bool IsSupported(string path) =>
        Path.GetExtension(path).ToLowerInvariant() is ".gcode" or ".gco" or ".g" or ".3mf" or ".stl";

    public static ImportResult Import(string path)
    {
        var ext = Path.GetExtension(path).ToLowerInvariant();
        return ext switch
        {
            ".gcode" or ".gco" or ".g" => GcodeParser.Parse(path),
            ".3mf" => ThreeMfParser.Parse(path),
            ".stl" => StlParser.Parse(path),
            ".bgcode" => throw new NotSupportedException("Binarny G-code (.bgcode) nie jest obsługiwany – wyeksportuj zwykły G-code (wyłącz „Binary G-code” w PrusaSlicer)."),
            _ => throw new NotSupportedException($"Nieobsługiwany typ pliku: {ext}")
        };
    }
}
