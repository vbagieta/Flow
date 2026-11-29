using System.Globalization;
using System.Text;

namespace Flow.Core.Import;

/// <summary>Odczyt plików STL (binarnych i tekstowych) – podgląd i objętość modelu.</summary>
public static class StlParser
{
    public static ImportResult Parse(string path)
    {
        var bytes = File.ReadAllBytes(path);
        return Parse(bytes, Path.GetFileName(path));
    }

    public static ImportResult Parse(byte[] data, string fileName)
    {
        var result = new ImportResult { FileName = fileName, Kind = "stl" };
        var positions = IsBinary(data) ? ReadBinary(data) : ReadAscii(data);
        int vertexCount = positions.Count / 3;
        var indices = Enumerable.Range(0, vertexCount - vertexCount % 3).ToArray();

        double volume = 0;
        for (int i = 0; i + 2 < indices.Length; i += 3)
            volume += ThreeMfParser.SignedVolume(positions, i, i + 1, i + 2);

        if (indices.Length > 0)
        {
            result.Mesh = new MeshData { Positions = positions.ToArray(), Indices = indices };
            result.ModelVolumeCm3 = Math.Round((decimal)Math.Abs(volume) / 1000m, 2);
        }
        result.Warnings.Add("Plik STL nie zawiera czasu druku ani zużycia filamentu – wpisz je ręcznie.");
        return result;
    }

    private static bool IsBinary(byte[] data)
    {
        if (data.Length < 84) return false;
        uint count = BitConverter.ToUInt32(data, 80);
        if (84 + (long)count * 50 == data.Length) return true;
        var head = Encoding.ASCII.GetString(data, 0, Math.Min(data.Length, 512)).TrimStart();
        return !(head.StartsWith("solid", StringComparison.OrdinalIgnoreCase) && head.Contains("facet", StringComparison.OrdinalIgnoreCase));
    }

    private static List<float> ReadBinary(byte[] data)
    {
        uint count = BitConverter.ToUInt32(data, 80);
        long max = (data.Length - 84) / 50;
        count = (uint)Math.Min(count, Math.Min(max, ThreeMfParser.MaxTriangles));
        var list = new List<float>((int)count * 9);
        int offset = 84;
        for (int t = 0; t < count; t++)
        {
            offset += 12; // normalna
            for (int k = 0; k < 9; k++)
            {
                list.Add(BitConverter.ToSingle(data, offset));
                offset += 4;
            }
            offset += 2;
        }
        return list;
    }

    private static List<float> ReadAscii(byte[] data)
    {
        var list = new List<float>();
        using var reader = new StringReader(Encoding.ASCII.GetString(data));
        string? line;
        while ((line = reader.ReadLine()) != null)
        {
            var t = line.Trim();
            if (!t.StartsWith("vertex", StringComparison.OrdinalIgnoreCase)) continue;
            var parts = t.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length < 4) continue;
            for (int i = 1; i <= 3; i++)
                list.Add(float.TryParse(parts[i], NumberStyles.Float, CultureInfo.InvariantCulture, out var f) ? f : 0f);
        }
        return list;
    }
}
