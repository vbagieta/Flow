using System.IO.Compression;
using System.Text;
using Flow.Core.Import;
using Xunit;

namespace Flow.Tests;

public class ImportParsersTests
{
    [Fact]
    public void ParsesBambuMultiFilamentGcodeAndToolpath()
    {
        const string gcode = """
            ; BambuStudio 01.09.03.50
            ; model printing time: 1h 20m 0s; total estimated time: 1h 30m 0s
            ; filament used [g] = 42.5, 0, 12.25, 0
            ; filament_type = PLA;PLA;PETG;ABS
            ; filament_colour = #000000;#FFFFFF;#0A2989;#FF0000
            G90
            M83
            T0
            G1 X0 Y0 Z0.2
            G1 X20 Y0 E1.2
            G1 X20 Y20 E1.2
            T2
            G1 X0 Y20 Z0.4 E1.0
            """;

        using var reader = new StringReader(gcode);
        var res = GcodeParser.Parse(reader, "test_ams.gcode");

        Assert.Equal("Bambu Studio", res.SlicerName);
        Assert.Equal(90m, res.PrintTimeMinutes);
        Assert.Equal(2, res.Filaments.Count);
        Assert.Equal(42.5m, res.Filaments[0].Grams);
        Assert.Equal("PLA", res.Filaments[0].MaterialType);
        Assert.Equal("#000000", res.Filaments[0].ColorHex);
        Assert.Equal(12.25m, res.Filaments[1].Grams);
        Assert.Equal("PETG", res.Filaments[1].MaterialType);
        Assert.Equal("#0A2989", res.Filaments[1].ColorHex);
        Assert.NotNull(res.Toolpath);
        Assert.Equal(3, res.Toolpath!.TotalSegments);
    }

    [Fact]
    public void ParsesThreeMfWithSliceInfoAndCubeMesh()
    {
        using var ms = new MemoryStream();
        using (var zip = new ZipArchive(ms, ZipArchiveMode.Create, leaveOpen: true))
        {
            void Add(string path, string content)
            {
                var e = zip.CreateEntry(path);
                using var w = new StreamWriter(e.Open(), Encoding.UTF8);
                w.Write(content);
            }

            Add("Metadata/slice_info.config", """
                <?xml version="1.0" encoding="UTF-8"?>
                <config>
                  <header><header_item key="X-BBL-Client-Type" value="slicer"/></header>
                  <plate>
                    <metadata key="prediction" value="3600"/>
                    <filament id="1" type="PLA" color="#C12E1F" used_m="10.5" used_g="31.4"/>
                    <filament id="2" type="PLA" color="#FFFFFF" used_m="2.0" used_g="6.1"/>
                  </plate>
                </config>
                """);

            // Sześcian 10x10x10 mm (objętość = 1.00 cm³)
            Add("3D/3dmodel.model", """
                <?xml version="1.0" encoding="UTF-8"?>
                <model unit="millimeter" xmlns="http://schemas.microsoft.com/3dmanufacturing/core/2015/02">
                  <resources>
                    <object id="1" type="model">
                      <mesh>
                        <vertices>
                          <vertex x="0" y="0" z="0"/><vertex x="10" y="0" z="0"/>
                          <vertex x="10" y="10" z="0"/><vertex x="0" y="10" z="0"/>
                          <vertex x="0" y="0" z="10"/><vertex x="10" y="0" z="10"/>
                          <vertex x="10" y="10" z="10"/><vertex x="0" y="10" z="10"/>
                        </vertices>
                        <triangles>
                          <triangle v1="0" v2="2" v3="1"/><triangle v1="0" v2="3" v3="2"/>
                          <triangle v1="4" v2="5" v3="6"/><triangle v1="4" v2="6" v3="7"/>
                          <triangle v1="0" v2="1" v3="5"/><triangle v1="0" v2="5" v3="4"/>
                          <triangle v1="2" v2="3" v3="7"/><triangle v1="2" v2="7" v3="6"/>
                          <triangle v1="1" v2="2" v3="6"/><triangle v1="1" v2="6" v3="5"/>
                          <triangle v1="3" v2="0" v3="4"/><triangle v1="3" v2="4" v3="7"/>
                        </triangles>
                      </mesh>
                    </object>
                  </resources>
                  <build><item objectid="1"/></build>
                </model>
                """);
        }

        ms.Position = 0;
        var res = ThreeMfParser.Parse(ms, "kostka.gcode.3mf");

        Assert.Equal("Bambu Studio", res.SlicerName);
        Assert.Equal(60m, res.PrintTimeMinutes);
        Assert.Equal(2, res.Filaments.Count);
        Assert.Equal(37.5m, res.TotalGrams);
        Assert.NotNull(res.Mesh);
        Assert.Equal(12, res.Mesh!.TriangleCount);
        Assert.Equal(1.00m, res.ModelVolumeCm3);
    }

    [Fact]
    public void ParsesAsciiStlCubeVolume()
    {
        const string stl = """
            solid cube
              facet normal 0 0 -1
                outer loop
                  vertex 0 0 0
                  vertex 10 10 0
                  vertex 10 0 0
                endloop
              endfacet
              facet normal 0 0 -1
                outer loop
                  vertex 0 0 0
                  vertex 0 10 0
                  vertex 10 10 0
                endloop
              endfacet
              facet normal 0 0 1
                outer loop
                  vertex 0 0 10
                  vertex 10 0 10
                  vertex 10 10 10
                endloop
              endfacet
              facet normal 0 0 1
                outer loop
                  vertex 0 0 10
                  vertex 10 10 10
                  vertex 0 10 10
                endloop
              endfacet
              facet normal 0 -1 0
                outer loop
                  vertex 0 0 0
                  vertex 10 0 0
                  vertex 10 0 10
                endloop
              endfacet
              facet normal 0 -1 0
                outer loop
                  vertex 0 0 0
                  vertex 10 0 10
                  vertex 0 0 10
                endloop
              endfacet
              facet normal 0 1 0
                outer loop
                  vertex 10 10 0
                  vertex 0 10 0
                  vertex 0 10 10
                endloop
              endfacet
              facet normal 0 1 0
                outer loop
                  vertex 10 10 0
                  vertex 0 10 10
                  vertex 10 10 10
                endloop
              endfacet
              facet normal 1 0 0
                outer loop
                  vertex 10 0 0
                  vertex 10 10 0
                  vertex 10 10 10
                endloop
              endfacet
              facet normal 1 0 0
                outer loop
                  vertex 10 0 0
                  vertex 10 10 10
                  vertex 10 0 10
                endloop
              endfacet
              facet normal -1 0 0
                outer loop
                  vertex 0 10 0
                  vertex 0 0 0
                  vertex 0 0 10
                endloop
              endfacet
              facet normal -1 0 0
                outer loop
                  vertex 0 10 0
                  vertex 0 0 10
                  vertex 0 10 10
                endloop
              endfacet
            endsolid cube
            """;

        var res = StlParser.Parse(Encoding.ASCII.GetBytes(stl), "cube.stl");
        Assert.NotNull(res.Mesh);
        Assert.Equal(12, res.Mesh!.TriangleCount);
        Assert.Equal(1.00m, res.ModelVolumeCm3);
    }
}
