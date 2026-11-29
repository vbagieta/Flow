namespace Flow.Core.Materials;

/// <summary>Wymagania materiału co do obudowy / komory drukarki.</summary>
public enum ChamberRequirement
{
    None,
    Enclosure,
    HeatedChamber
}

public sealed record MaterialTypeInfo(string Name, string Description, ChamberRequirement Chamber, decimal DefaultDensity);

/// <summary>Słownik typów materiałów używany w filamentach i profilach poboru mocy drukarek.</summary>
public static class MaterialTypes
{
    public static IReadOnlyList<MaterialTypeInfo> All { get; } =
    [
        new("PLA", "Polilaktyd – najpopularniejszy materiał", ChamberRequirement.None, 1.24m),
        new("PLA-CF", "PLA z włóknem węglowym", ChamberRequirement.None, 1.29m),
        new("PETG", "Politereftalan etylenu z glikolem", ChamberRequirement.None, 1.27m),
        new("PETG-CF", "PETG z włóknem węglowym", ChamberRequirement.None, 1.30m),
        new("ABS", "Akrylonitryl-butadien-styren", ChamberRequirement.Enclosure, 1.04m),
        new("ASA", "Akrylonitryl-styren-akrylan (odporny na UV)", ChamberRequirement.Enclosure, 1.07m),
        new("TPU", "Elastomer termoplastyczny (elastyczny)", ChamberRequirement.None, 1.21m),
        new("PA", "Poliamid (nylon)", ChamberRequirement.HeatedChamber, 1.14m),
        new("PA-CF", "Poliamid z włóknem węglowym", ChamberRequirement.HeatedChamber, 1.20m),
        new("PC", "Poliwęglan", ChamberRequirement.HeatedChamber, 1.20m),
        new("HIPS", "Polistyren wysokoudarowy", ChamberRequirement.Enclosure, 1.04m),
        new("PVA", "Materiał podporowy rozpuszczalny w wodzie", ChamberRequirement.None, 1.23m),
        new("PP", "Polipropylen", ChamberRequirement.None, 0.90m),
        new("Inny", "Inny materiał", ChamberRequirement.None, 1.24m),
    ];

    public static IReadOnlyList<string> Names { get; } = All.Select(m => m.Name).ToList();

    public static MaterialTypeInfo? Find(string? name)
    {
        if (string.IsNullOrWhiteSpace(name)) return null;
        var n = name.Trim();
        var exact = All.FirstOrDefault(m => string.Equals(m.Name, n, StringComparison.OrdinalIgnoreCase));
        if (exact != null) return exact;
        // np. "PLA Basic", "PETG HF", "PA6-CF" → dopasowanie po prefiksie
        var normalized = n.ToUpperInvariant().Replace(" ", "-");
        return All.Where(m => m.Name != "Inny")
                  .OrderByDescending(m => m.Name.Length)
                  .FirstOrDefault(m => normalized.StartsWith(m.Name, StringComparison.OrdinalIgnoreCase));
    }

    public static decimal DensityFor(string? name) => Find(name)?.DefaultDensity ?? 1.24m;

    /// <summary>Zwraca ostrzeżenie, jeśli drukarka nie spełnia wymagań materiału (albo null).</summary>
    public static string? CheckPrinterCompatibility(string? materialType, bool printerEnclosed, bool printerHeatedChamber)
    {
        var info = Find(materialType);
        if (info == null) return null;
        return info.Chamber switch
        {
            ChamberRequirement.HeatedChamber when !printerHeatedChamber =>
                $"{info.Name}: zalecana drukarka z grzaną komorą.",
            ChamberRequirement.Enclosure when !printerEnclosed && !printerHeatedChamber =>
                $"{info.Name}: zalecana drukarka z zamkniętą obudową.",
            _ => null
        };
    }
}
