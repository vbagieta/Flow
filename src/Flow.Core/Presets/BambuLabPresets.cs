using System.Collections.ObjectModel;
using System.Text.Json;
using System.Text.Json.Serialization;
using Flow.Core.Models;

namespace Flow.Core.Presets;

/// <summary>Wbudowane presety drukarek i modułów AMS Bambu Lab zgodne ze schematem v1.2.</summary>
public static class BambuLabPresets
{
    public const string SchemaJson = """
    {
      "schema_version": "1.2",
      "currency": "PLN",
      "metadata": {
        "data_nature": "official_power_specs_and_estimated_cost_model",
        "power_data_source": "Bambu Lab Official Wiki (220-240V AC, 25°C ambient)",
        "estimated_fields": [
          "power_watts.avg_petg (for models without official PETG benchmark)",
          "power_watts.chamber_heating.avg_maintain_delta_w",
          "depreciation.estimated_price_pln",
          "depreciation.lifespan_hours",
          "depreciation.hourly_rate_pln",
          "depreciation.maintenance_buffer_pln_h",
          "multicolor_waste.avg_purge_per_swap_g"
        ]
      },
      "printers": [
        {
          "id": "bambu_a1_mini",
          "name": "Bambu Lab A1 mini",
          "series": "A",
          "kinematics": "Bed-slinger",
          "enclosure": "open",
          "heated_chamber": false,
          "nozzle_count": 1,
          "max_nozzle_count": 1,
          "build_volume_mm": { "x": 180, "y": 180, "z": 180 },
          "max_temps_c": { "nozzle": 300, "bed": 80, "chamber": null },
          "power_watts": {
            "peak": 150,
            "idle": 6.7,
            "avg_pla": 80,
            "avg_petg": 75,
            "avg_engineering": null,
            "chamber_heating": null
          },
          "depreciation": {
            "estimated_price_pln": 950,
            "lifespan_hours": 3500,
            "hourly_rate_pln": 0.27,
            "maintenance_buffer_pln_h": 0.15
          },
          "multicolor_waste": {
            "supports_ams": true,
            "compatible_ams": ["ams_lite"],
            "avg_purge_per_swap_g": 0.65,
            "requires_prime_tower": true
          }
        },
        {
          "id": "bambu_a1",
          "name": "Bambu Lab A1",
          "series": "A",
          "kinematics": "Bed-slinger",
          "enclosure": "open",
          "heated_chamber": false,
          "nozzle_count": 1,
          "max_nozzle_count": 1,
          "build_volume_mm": { "x": 256, "y": 256, "z": 256 },
          "max_temps_c": { "nozzle": 300, "bed": 100, "chamber": null },
          "power_watts": {
            "peak": 1300,
            "idle": 4.8,
            "avg_pla": 95,
            "avg_petg": 120,
            "avg_engineering": 200,
            "chamber_heating": null
          },
          "depreciation": {
            "estimated_price_pln": 1650,
            "lifespan_hours": 4000,
            "hourly_rate_pln": 0.41,
            "maintenance_buffer_pln_h": 0.20
          },
          "multicolor_waste": {
            "supports_ams": true,
            "compatible_ams": ["ams_lite"],
            "avg_purge_per_swap_g": 0.65,
            "requires_prime_tower": true
          }
        },
        {
          "id": "bambu_a2l",
          "name": "Bambu Lab A2L",
          "series": "A",
          "kinematics": "Bed-slinger",
          "enclosure": "open",
          "heated_chamber": false,
          "nozzle_count": 1,
          "max_nozzle_count": 1,
          "build_volume_mm": { "x": 330, "y": 320, "z": 325 },
          "max_temps_c": { "nozzle": 300, "bed": 80, "chamber": null },
          "power_watts": {
            "peak": 1000,
            "idle": 5.3,
            "avg_pla": 145,
            "avg_petg": 175,
            "avg_engineering": null,
            "chamber_heating": null
          },
          "depreciation": {
            "estimated_price_pln": 2200,
            "lifespan_hours": 4000,
            "hourly_rate_pln": 0.55,
            "maintenance_buffer_pln_h": 0.25
          },
          "multicolor_waste": {
            "supports_ams": true,
            "compatible_ams": ["ams_lite", "ams_2_pro"],
            "avg_purge_per_swap_g": 0.70,
            "requires_prime_tower": true
          }
        },
        {
          "id": "bambu_p1p",
          "name": "Bambu Lab P1P",
          "series": "P",
          "kinematics": "CoreXY",
          "enclosure": "open",
          "heated_chamber": false,
          "nozzle_count": 1,
          "max_nozzle_count": 1,
          "build_volume_mm": { "x": 256, "y": 256, "z": 256 },
          "max_temps_c": { "nozzle": 300, "bed": 100, "chamber": null },
          "power_watts": {
            "peak": 1000,
            "idle": 5.3,
            "avg_pla": 110,
            "avg_petg": 135,
            "avg_engineering": 170,
            "chamber_heating": null
          },
          "depreciation": {
            "estimated_price_pln": 2300,
            "lifespan_hours": 5000,
            "hourly_rate_pln": 0.46,
            "maintenance_buffer_pln_h": 0.25
          },
          "multicolor_waste": {
            "supports_ams": true,
            "compatible_ams": ["ams_gen1", "ams_2_pro", "ams_ht"],
            "avg_purge_per_swap_g": 0.75,
            "requires_prime_tower": true
          }
        },
        {
          "id": "bambu_p1s",
          "name": "Bambu Lab P1S",
          "series": "P",
          "kinematics": "CoreXY",
          "enclosure": "passive",
          "heated_chamber": false,
          "nozzle_count": 1,
          "max_nozzle_count": 1,
          "build_volume_mm": { "x": 256, "y": 256, "z": 256 },
          "max_temps_c": { "nozzle": 300, "bed": 100, "chamber": null },
          "power_watts": {
            "peak": 1000,
            "idle": 5.9,
            "avg_pla": 105,
            "avg_petg": 120,
            "avg_engineering": 140,
            "chamber_heating": null
          },
          "depreciation": {
            "estimated_price_pln": 2700,
            "lifespan_hours": 5500,
            "hourly_rate_pln": 0.49,
            "maintenance_buffer_pln_h": 0.25
          },
          "multicolor_waste": {
            "supports_ams": true,
            "compatible_ams": ["ams_gen1", "ams_2_pro", "ams_ht"],
            "avg_purge_per_swap_g": 0.75,
            "requires_prime_tower": true
          }
        },
        {
          "id": "bambu_p2s",
          "name": "Bambu Lab P2S",
          "series": "P",
          "kinematics": "CoreXY",
          "enclosure": "passive",
          "heated_chamber": false,
          "nozzle_count": 1,
          "max_nozzle_count": 1,
          "build_volume_mm": { "x": 256, "y": 256, "z": 256 },
          "max_temps_c": { "nozzle": 300, "bed": 110, "chamber": null },
          "power_watts": {
            "peak": 1200,
            "idle": 8.0,
            "avg_pla": 200,
            "avg_petg": 220,
            "avg_engineering": 250,
            "chamber_heating": null
          },
          "depreciation": {
            "estimated_price_pln": 3200,
            "lifespan_hours": 6000,
            "hourly_rate_pln": 0.53,
            "maintenance_buffer_pln_h": 0.30
          },
          "multicolor_waste": {
            "supports_ams": true,
            "compatible_ams": ["ams_gen1", "ams_2_pro", "ams_ht"],
            "avg_purge_per_swap_g": 0.70,
            "requires_prime_tower": true
          }
        },
        {
          "id": "bambu_p3c",
          "name": "Bambu Lab P3C (Swaptek 5-Tool, expandable to 7)",
          "series": "P",
          "kinematics": "CoreXY",
          "enclosure": "passive",
          "heated_chamber": false,
          "nozzle_count": 5,
          "max_nozzle_count": 7,
          "build_volume_mm": { "x": 256, "y": 256, "z": 260 },
          "max_temps_c": { "nozzle": 300, "bed": 110, "chamber": null },
          "power_watts": {
            "peak": 1200,
            "idle": 12.5,
            "avg_pla": 210,
            "avg_petg": 240,
            "avg_engineering": 280,
            "chamber_heating": null
          },
          "depreciation": {
            "estimated_price_pln": 4800,
            "lifespan_hours": 6500,
            "hourly_rate_pln": 0.74,
            "maintenance_buffer_pln_h": 0.45
          },
          "multicolor_waste": {
            "supports_ams": true,
            "compatible_ams": ["ams_3p", "ams_2_pro", "ams_ht"],
            "avg_purge_per_swap_g": 0.05,
            "requires_prime_tower": true
          }
        },
        {
          "id": "bambu_x1c",
          "name": "Bambu Lab X1 Carbon",
          "series": "X",
          "kinematics": "CoreXY",
          "enclosure": "passive",
          "heated_chamber": false,
          "nozzle_count": 1,
          "max_nozzle_count": 1,
          "build_volume_mm": { "x": 256, "y": 256, "z": 256 },
          "max_temps_c": { "nozzle": 300, "bed": 110, "chamber": null },
          "power_watts": {
            "peak": 1000,
            "idle": 9.3,
            "avg_pla": 105,
            "avg_petg": 125,
            "avg_engineering": 150,
            "chamber_heating": null
          },
          "depreciation": {
            "estimated_price_pln": 4600,
            "lifespan_hours": 6500,
            "hourly_rate_pln": 0.71,
            "maintenance_buffer_pln_h": 0.35
          },
          "multicolor_waste": {
            "supports_ams": true,
            "compatible_ams": ["ams_gen1", "ams_2_pro", "ams_ht"],
            "avg_purge_per_swap_g": 0.75,
            "requires_prime_tower": true
          }
        },
        {
          "id": "bambu_x1e",
          "name": "Bambu Lab X1E",
          "series": "X",
          "kinematics": "CoreXY",
          "enclosure": "active",
          "heated_chamber": true,
          "nozzle_count": 1,
          "max_nozzle_count": 1,
          "build_volume_mm": { "x": 256, "y": 256, "z": 256 },
          "max_temps_c": { "nozzle": 320, "bed": 110, "chamber": 60 },
          "power_watts": {
            "peak": 1350,
            "idle": 15.8,
            "avg_pla": 185,
            "avg_petg": 205,
            "avg_engineering": 175,
            "chamber_heating": {
              "supported": true,
              "heater_rated_w": 380,
              "avg_maintain_delta_w": 85,
              "included_in_avg_engineering": false
            }
          },
          "depreciation": {
            "estimated_price_pln": 10500,
            "lifespan_hours": 8000,
            "hourly_rate_pln": 1.31,
            "maintenance_buffer_pln_h": 0.50
          },
          "multicolor_waste": {
            "supports_ams": true,
            "compatible_ams": ["ams_gen1", "ams_2_pro", "ams_ht"],
            "avg_purge_per_swap_g": 0.75,
            "requires_prime_tower": true
          }
        },
        {
          "id": "bambu_x2d",
          "name": "Bambu Lab X2D (Dual Nozzle)",
          "series": "X",
          "kinematics": "CoreXY",
          "enclosure": "active",
          "heated_chamber": true,
          "nozzle_count": 2,
          "max_nozzle_count": 2,
          "build_volume_mm": { "x": 256, "y": 256, "z": 260 },
          "max_temps_c": { "nozzle": 300, "bed": 120, "chamber": 65 },
          "power_watts": {
            "peak": 1600,
            "idle": 8.0,
            "avg_pla": 250,
            "avg_petg": 270,
            "avg_engineering": 400,
            "chamber_heating": {
              "supported": true,
              "heater_rated_w": 450,
              "avg_maintain_delta_w": 150,
              "included_in_avg_engineering": false
            }
          },
          "depreciation": {
            "estimated_price_pln": 6500,
            "lifespan_hours": 7500,
            "hourly_rate_pln": 0.87,
            "maintenance_buffer_pln_h": 0.45
          },
          "multicolor_waste": {
            "supports_ams": true,
            "compatible_ams": ["ams_2_pro", "ams_ht"],
            "avg_purge_per_swap_g": 0.05,
            "requires_prime_tower": true
          }
        },
        {
          "id": "bambu_h2s",
          "name": "Bambu Lab H2S",
          "series": "H",
          "kinematics": "CoreXY",
          "enclosure": "active",
          "heated_chamber": true,
          "nozzle_count": 1,
          "max_nozzle_count": 1,
          "build_volume_mm": { "x": 340, "y": 320, "z": 340 },
          "max_temps_c": { "nozzle": 350, "bed": 120, "chamber": 65 },
          "power_watts": {
            "peak": 2050,
            "idle": 26.5,
            "avg_pla": 200,
            "avg_petg": 180,
            "avg_engineering": 215,
            "chamber_heating": {
              "supported": true,
              "heater_rated_w": 600,
              "avg_maintain_delta_w": 115,
              "included_in_avg_engineering": false
            }
          },
          "depreciation": {
            "estimated_price_pln": 7500,
            "lifespan_hours": 8000,
            "hourly_rate_pln": 0.94,
            "maintenance_buffer_pln_h": 0.50
          },
          "multicolor_waste": {
            "supports_ams": true,
            "compatible_ams": ["ams_2_pro", "ams_ht"],
            "avg_purge_per_swap_g": 0.80,
            "requires_prime_tower": true
          }
        },
        {
          "id": "bambu_h2d",
          "name": "Bambu Lab H2D / H2D Pro",
          "series": "H",
          "kinematics": "CoreXY IDEX",
          "enclosure": "active",
          "heated_chamber": true,
          "nozzle_count": 2,
          "max_nozzle_count": 2,
          "build_volume_mm": { "x": 350, "y": 320, "z": 325 },
          "max_temps_c": { "nozzle": 350, "bed": 120, "chamber": 65 },
          "power_watts": {
            "peak": 2200,
            "idle": 26.0,
            "avg_pla": 197,
            "avg_petg": 150,
            "avg_engineering": 255,
            "chamber_heating": {
              "supported": true,
              "heater_rated_w": 600,
              "avg_maintain_delta_w": 140,
              "included_in_avg_engineering": false
            }
          },
          "depreciation": {
            "estimated_price_pln": 9500,
            "lifespan_hours": 8500,
            "hourly_rate_pln": 1.12,
            "maintenance_buffer_pln_h": 0.60
          },
          "multicolor_waste": {
            "supports_ams": true,
            "compatible_ams": ["ams_2_pro", "ams_ht"],
            "avg_purge_per_swap_g": 0.05,
            "requires_prime_tower": true
          }
        },
        {
          "id": "bambu_h2c",
          "name": "Bambu Lab H2C (Vortek 7-Hotend)",
          "series": "H",
          "kinematics": "CoreXY",
          "enclosure": "active",
          "heated_chamber": true,
          "nozzle_count": 7,
          "max_nozzle_count": 7,
          "build_volume_mm": { "x": 330, "y": 320, "z": 325 },
          "max_temps_c": { "nozzle": 350, "bed": 120, "chamber": 65 },
          "power_watts": {
            "peak": 1800,
            "idle": 28.6,
            "avg_pla": 200,
            "avg_petg": 193,
            "avg_engineering": 199,
            "chamber_heating": {
              "supported": true,
              "heater_rated_w": 600,
              "avg_maintain_delta_w": 95,
              "included_in_avg_engineering": false
            }
          },
          "depreciation": {
            "estimated_price_pln": 11500,
            "lifespan_hours": 9000,
            "hourly_rate_pln": 1.28,
            "maintenance_buffer_pln_h": 0.70
          },
          "multicolor_waste": {
            "supports_ams": true,
            "compatible_ams": ["ams_2_pro", "ams_ht"],
            "avg_purge_per_swap_g": 0.05,
            "requires_prime_tower": true
          }
        },
        {
          "id": "bambu_h3c",
          "name": "Bambu Lab H3C (9-Tool Swaptek)",
          "series": "H",
          "kinematics": "CoreXY",
          "enclosure": "active",
          "heated_chamber": true,
          "nozzle_count": 9,
          "max_nozzle_count": 9,
          "build_volume_mm": { "x": 330, "y": 320, "z": 325 },
          "max_temps_c": { "nozzle": 350, "bed": 120, "chamber": 65 },
          "power_watts": {
            "peak": 2250,
            "idle": 12.5,
            "avg_pla": 240,
            "avg_petg": 320,
            "avg_engineering": 380,
            "chamber_heating": {
              "supported": true,
              "heater_rated_w": 600,
              "avg_maintain_delta_w": 160,
              "included_in_avg_engineering": false
            }
          },
          "depreciation": {
            "estimated_price_pln": 13500,
            "lifespan_hours": 9500,
            "hourly_rate_pln": 1.42,
            "maintenance_buffer_pln_h": 0.80
          },
          "multicolor_waste": {
            "supports_ams": true,
            "compatible_ams": ["ams_2_pro", "ams_ht"],
            "avg_purge_per_swap_g": 0.05,
            "requires_prime_tower": true
          }
        }
      ],
      "ams_addons": [
        {
          "id": "ams_lite",
          "name": "AMS lite",
          "slots": 4,
          "active_drying": false,
          "power_watts": { "standby": 1.0, "printing": 3.7, "drying": 0 }
        },
        {
          "id": "ams_gen1",
          "name": "AMS (Gen 1)",
          "slots": 4,
          "active_drying": false,
          "power_watts": { "standby": 1.0, "printing": 5.8, "drying": 0 }
        },
        {
          "id": "ams_2_pro",
          "name": "AMS 2 Pro",
          "slots": 4,
          "active_drying": true,
          "power_watts": { "standby": 1.0, "printing": 12.0, "drying": 80.0 }
        },
        {
          "id": "ams_3p",
          "name": "AMS 3P",
          "slots": 7,
          "active_drying": true,
          "power_watts": { "standby": 1.5, "printing": 12.0, "drying": 52.0 }
        },
        {
          "id": "ams_ht",
          "name": "AMS HT",
          "slots": 1,
          "active_drying": true,
          "power_watts": { "standby": 2.5, "printing": 12.0, "drying": 170.0 }
        }
      ],
      "material_profiles_mapping": {
        "standard_low_temp": {
          "materials": ["PLA", "PLA+", "PLA-CF", "TPU"],
          "power_field": "avg_pla",
          "default_chamber_heating": false,
          "min_bed_temp_c": 35
        },
        "medium_temp": {
          "materials": ["PETG", "PETG-CF", "BVOH", "PVA"],
          "power_field": "avg_petg",
          "default_chamber_heating": false,
          "min_bed_temp_c": 70
        },
        "high_temp_engineering": {
          "materials": ["ABS", "ASA", "PC", "PA", "PAHT-CF", "PET-CF", "PPA-CF", "PPS-CF"],
          "power_field": "avg_engineering",
          "default_chamber_heating": true,
          "min_bed_temp_c": 100
        }
      }
    }
    """;

    private static readonly BambuCatalogRoot Catalog =
        JsonSerializer.Deserialize<BambuCatalogRoot>(SchemaJson)
        ?? throw new InvalidOperationException("Nie udało się wczytać wbudowanych presetów Bambu Lab.");

    public static IReadOnlyList<BambuPrinterPreset> Printers => Catalog.Printers;
    public static IReadOnlyList<BambuAmsAddonPreset> AmsAddons => Catalog.AmsAddons;
    public static BambuMaterialProfilesMapping MaterialProfilesMapping => Catalog.MaterialProfilesMapping;

    private static readonly HashSet<string> HighTempMaterials =
        new(Catalog.MaterialProfilesMapping.HighTempEngineering.Materials, StringComparer.OrdinalIgnoreCase);

    public static bool IsHighTempEngineering(string? materialType) =>
        !string.IsNullOrWhiteSpace(materialType) && HighTempMaterials.Contains(materialType.Trim());

    public static Printer ToPrinter(BambuPrinterPreset preset)
    {
        string model = preset.Name.StartsWith("Bambu Lab ", StringComparison.OrdinalIgnoreCase)
            ? preset.Name["Bambu Lab ".Length..]
            : preset.Name;

        var profiles = new ObservableCollection<PrinterPowerProfile>();
        foreach (var mat in Catalog.MaterialProfilesMapping.StandardLowTemp.Materials)
            profiles.Add(new PrinterPowerProfile { MaterialType = mat, AveragePowerWatts = preset.PowerWatts.AvgPla });
        foreach (var mat in Catalog.MaterialProfilesMapping.MediumTemp.Materials)
            profiles.Add(new PrinterPowerProfile { MaterialType = mat, AveragePowerWatts = preset.PowerWatts.AvgPetg });
        if (preset.PowerWatts.AvgEngineering is decimal engWatts)
        {
            foreach (var mat in Catalog.MaterialProfilesMapping.HighTempEngineering.Materials)
                profiles.Add(new PrinterPowerProfile { MaterialType = mat, AveragePowerWatts = engWatts });
        }

        bool isMultiNozzle = preset.MaxNozzleCount > 1;
        bool isEnclosed = !string.Equals(preset.Enclosure, "open", StringComparison.OrdinalIgnoreCase);

        var notesParts = new List<string>
        {
            $"Seria {preset.Series} • {preset.Kinematics} • Szczyt: {preset.PowerWatts.Peak:0} W, Czuwanie: {preset.PowerWatts.Idle:0.#} W"
        };
        if (preset.MulticolorWaste.CompatibleAms.Count > 0)
            notesParts.Add($"Kompatybilny AMS: {string.Join(", ", preset.MulticolorWaste.CompatibleAms)}");

        return new Printer
        {
            Manufacturer = "Bambu Lab",
            Model = model,
            PurchasePrice = preset.Depreciation.EstimatedPricePln,
            ResidualValue = 0m,
            LifetimeHours = preset.Depreciation.LifespanHours,
            MaintenanceCostPerHour = preset.Depreciation.MaintenanceBufferPlnH,
            IsEnclosed = isEnclosed,
            HasHeatedChamber = preset.HeatedChamber,
            MaxChamberTemperature = preset.MaxTempsC.Chamber ?? 0,
            BuildVolumeX = preset.BuildVolumeMm.X,
            BuildVolumeY = preset.BuildVolumeMm.Y,
            BuildVolumeZ = preset.BuildVolumeMm.Z,
            MaxNozzleTemperature = preset.MaxTempsC.Nozzle,
            MaxFilaments = Math.Max(4, preset.NozzleCount),
            DefaultPowerWatts = preset.PowerWatts.AvgPla,
            IdlePowerWatts = preset.PowerWatts.Idle,
            PeakPowerWatts = preset.PowerWatts.Peak,
            AvgPurgePerSwapGrams = preset.MulticolorWaste.AvgPurgePerSwapG,
            ChamberHeatingDeltaWatts = preset.PowerWatts.ChamberHeating?.AvgMaintainDeltaW ?? 0m,
            MultiNozzleEnabled = isMultiNozzle,
            MultiNozzlePowerWatts = isMultiNozzle ? 75m : 0m,
            Notes = string.Join(" | ", notesParts),
            PowerProfiles = profiles,
            AmsUnits = []
        };
    }
}

public sealed class BambuCatalogRoot
{
    [JsonPropertyName("schema_version")] public string SchemaVersion { get; set; } = "";
    [JsonPropertyName("printers")] public List<BambuPrinterPreset> Printers { get; set; } = [];
    [JsonPropertyName("ams_addons")] public List<BambuAmsAddonPreset> AmsAddons { get; set; } = [];
    [JsonPropertyName("material_profiles_mapping")] public BambuMaterialProfilesMapping MaterialProfilesMapping { get; set; } = new();
}

public sealed class BambuPrinterPreset
{
    [JsonPropertyName("id")] public string Id { get; set; } = "";
    [JsonPropertyName("name")] public string Name { get; set; } = "";
    [JsonPropertyName("series")] public string Series { get; set; } = "";
    [JsonPropertyName("kinematics")] public string Kinematics { get; set; } = "";
    [JsonPropertyName("enclosure")] public string Enclosure { get; set; } = "open";
    [JsonPropertyName("heated_chamber")] public bool HeatedChamber { get; set; }
    [JsonPropertyName("nozzle_count")] public int NozzleCount { get; set; } = 1;
    [JsonPropertyName("max_nozzle_count")] public int MaxNozzleCount { get; set; } = 1;
    [JsonPropertyName("build_volume_mm")] public BambuBuildVolume BuildVolumeMm { get; set; } = new();
    [JsonPropertyName("max_temps_c")] public BambuMaxTemps MaxTempsC { get; set; } = new();
    [JsonPropertyName("power_watts")] public BambuPowerWatts PowerWatts { get; set; } = new();
    [JsonPropertyName("depreciation")] public BambuDepreciation Depreciation { get; set; } = new();
    [JsonPropertyName("multicolor_waste")] public BambuMulticolorWaste MulticolorWaste { get; set; } = new();
}

public sealed class BambuBuildVolume
{
    [JsonPropertyName("x")] public int X { get; set; }
    [JsonPropertyName("y")] public int Y { get; set; }
    [JsonPropertyName("z")] public int Z { get; set; }
}

public sealed class BambuMaxTemps
{
    [JsonPropertyName("nozzle")] public int Nozzle { get; set; }
    [JsonPropertyName("bed")] public int Bed { get; set; }
    [JsonPropertyName("chamber")] public int? Chamber { get; set; }
}

public sealed class BambuPowerWatts
{
    [JsonPropertyName("peak")] public decimal Peak { get; set; }
    [JsonPropertyName("idle")] public decimal Idle { get; set; }
    [JsonPropertyName("avg_pla")] public decimal AvgPla { get; set; }
    [JsonPropertyName("avg_petg")] public decimal AvgPetg { get; set; }
    [JsonPropertyName("avg_engineering")] public decimal? AvgEngineering { get; set; }
    [JsonPropertyName("chamber_heating")] public BambuChamberHeating? ChamberHeating { get; set; }
}

public sealed class BambuChamberHeating
{
    [JsonPropertyName("supported")] public bool Supported { get; set; }
    [JsonPropertyName("heater_rated_w")] public decimal HeaterRatedW { get; set; }
    [JsonPropertyName("avg_maintain_delta_w")] public decimal AvgMaintainDeltaW { get; set; }
    [JsonPropertyName("included_in_avg_engineering")] public bool IncludedInAvgEngineering { get; set; }
}

public sealed class BambuDepreciation
{
    [JsonPropertyName("estimated_price_pln")] public decimal EstimatedPricePln { get; set; }
    [JsonPropertyName("lifespan_hours")] public decimal LifespanHours { get; set; }
    [JsonPropertyName("hourly_rate_pln")] public decimal HourlyRatePln { get; set; }
    [JsonPropertyName("maintenance_buffer_pln_h")] public decimal MaintenanceBufferPlnH { get; set; }
}

public sealed class BambuMulticolorWaste
{
    [JsonPropertyName("supports_ams")] public bool SupportsAms { get; set; }
    [JsonPropertyName("compatible_ams")] public List<string> CompatibleAms { get; set; } = [];
    [JsonPropertyName("avg_purge_per_swap_g")] public decimal AvgPurgePerSwapG { get; set; }
    [JsonPropertyName("requires_prime_tower")] public bool RequiresPrimeTower { get; set; }
}

public sealed class BambuAmsAddonPreset
{
    [JsonPropertyName("id")] public string Id { get; set; } = "";
    [JsonPropertyName("name")] public string Name { get; set; } = "";
    [JsonPropertyName("slots")] public int Slots { get; set; }
    [JsonPropertyName("active_drying")] public bool ActiveDrying { get; set; }
    [JsonPropertyName("power_watts")] public BambuAmsPowerWatts PowerWatts { get; set; } = new();
}

public sealed class BambuAmsPowerWatts
{
    [JsonPropertyName("standby")] public decimal Standby { get; set; }
    [JsonPropertyName("printing")] public decimal Printing { get; set; }
    [JsonPropertyName("drying")] public decimal Drying { get; set; }
}

public sealed class BambuMaterialProfilesMapping
{
    [JsonPropertyName("standard_low_temp")] public BambuMaterialProfileGroup StandardLowTemp { get; set; } = new();
    [JsonPropertyName("medium_temp")] public BambuMaterialProfileGroup MediumTemp { get; set; } = new();
    [JsonPropertyName("high_temp_engineering")] public BambuMaterialProfileGroup HighTempEngineering { get; set; } = new();
}

public sealed class BambuMaterialProfileGroup
{
    [JsonPropertyName("materials")] public List<string> Materials { get; set; } = [];
    [JsonPropertyName("power_field")] public string PowerField { get; set; } = "";
    [JsonPropertyName("default_chamber_heating")] public bool DefaultChamberHeating { get; set; }
    [JsonPropertyName("min_bed_temp_c")] public int MinBedTempC { get; set; }
}
