using System.Collections.ObjectModel;
using System.IO;
using System.Windows;
using System.Windows.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Flow.App.Controls;
using Flow.Core.Models;
using Flow.Infrastructure;
using Flow.Infrastructure.Backup;
using Flow.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Win32;

namespace Flow.App.ViewModels;

public partial class SettingsViewModel : ObservableObject
{
    private readonly AppServices _services;

    public IReadOnlyList<decimal> VatOptions { get; } = [23m, 0m];
    public ObservableCollection<BackupInfo> Backups { get; } = [];

    [ObservableProperty] private CompanySettings settings = new();
    [ObservableProperty] private BitmapImage? logoPreview;
    [ObservableProperty] private int newTierQty = 10;
    [ObservableProperty] private decimal newTierDiscount = 5m;
    [ObservableProperty] private bool isCompanyTabActive = true;
    [ObservableProperty] private bool isPricingTabActive;
    [ObservableProperty] private bool isBackupTabActive;

    public string DataDirectoryPath => AppPaths.DataDir;
    public string BackupsDirectoryPath => AppPaths.BackupsDir;

    public SettingsViewModel(AppServices services)
    {
        _services = services;
    }

    public async Task LoadAsync()
    {
        Settings = await _services.Data.GetSettingsAsync();
        RefreshLogoPreview();
        RefreshBackupsList();
    }

    private void RefreshLogoPreview()
    {
        if (Settings.Logo is { Length: > 0 } bytes)
        {
            try
            {
                var img = new BitmapImage();
                using var ms = new MemoryStream(bytes);
                img.BeginInit();
                img.CacheOption = BitmapCacheOption.OnLoad;
                img.StreamSource = ms;
                img.EndInit();
                img.Freeze();
                LogoPreview = img;
                return;
            }
            catch { }
        }
        LogoPreview = null;
    }

    public void RefreshBackupsList()
    {
        Backups.Clear();
        foreach (var b in _services.Backup.ListBackups())
            Backups.Add(b);
    }

    [RelayCommand]
    private void ChooseLogo()
    {
        var dlg = new OpenFileDialog
        {
            Title = "Wybierz logo firmy",
            Filter = "Obrazy (*.png;*.jpg;*.jpeg;*.webp)|*.png;*.jpg;*.jpeg;*.webp|Wszystkie pliki|*.*"
        };
        if (dlg.ShowDialog() != true) return;
        try
        {
            var bytes = File.ReadAllBytes(dlg.FileName);
            if (bytes.Length > 5 * 1024 * 1024)
            {
                _services.Notify("Plik logo jest za duży (maks. 5 MB).", isError: true);
                return;
            }
            Settings.Logo = bytes;
            RefreshLogoPreview();
        }
        catch (Exception ex)
        {
            _services.Notify("Nie udało się wczytać logo: " + ex.Message, isError: true);
        }
    }

    [RelayCommand]
    private void RemoveLogo()
    {
        Settings.Logo = null;
        LogoPreview = null;
    }

    [RelayCommand]
    private void AddDiscountTier()
    {
        if (NewTierQty <= 1 || NewTierDiscount <= 0) return;
        var existing = Settings.QuantityDiscountTiers.FirstOrDefault(t => t.MinQuantity == NewTierQty);
        if (existing != null)
        {
            existing.DiscountPercent = NewTierDiscount;
        }
        else
        {
            Settings.QuantityDiscountTiers.Add(new QuantityDiscountTier
            {
                CompanySettingsId = Settings.Id,
                MinQuantity = NewTierQty,
                DiscountPercent = NewTierDiscount
            });
            var sorted = Settings.QuantityDiscountTiers.OrderBy(t => t.MinQuantity).ToList();
            Settings.QuantityDiscountTiers.Clear();
            foreach (var t in sorted) Settings.QuantityDiscountTiers.Add(t);
        }
    }

    [RelayCommand]
    private void RemoveDiscountTier(QuantityDiscountTier? tier)
    {
        if (tier != null) Settings.QuantityDiscountTiers.Remove(tier);
    }

    [RelayCommand]
    private async Task SaveAsync()
    {
        await _services.Data.SaveSettingsAsync(Settings);
        _services.RaiseCatalogChanged();
        _services.Notify("Zapisano ustawienia firmy i parametry wyceny.");
    }

    [RelayCommand]
    private async Task CreateBackupAsync()
    {
        var dlg = new SaveFileDialog
        {
            Title = "Zapisz kopię zapasową Flow",
            Filter = BackupService.FileDialogFilter,
            DefaultExt = BackupService.FileExtension,
            FileName = $"Flow_kopia_{DateTime.Now:yyyy-MM-dd_HH-mm}{BackupService.FileExtension}",
            InitialDirectory = Directory.Exists(AppPaths.BackupsDir) ? AppPaths.BackupsDir : null
        };
        if (dlg.ShowDialog() != true) return;
        try
        {
            await _services.Backup.CreateBackupAsync(dlg.FileName);
            RefreshBackupsList();
            _services.Notify($"Utworzono kopię zapasową: {Path.GetFileName(dlg.FileName)}");
        }
        catch (Exception ex)
        {
            _services.Notify("Błąd tworzenia kopii: " + ex.Message, isError: true);
        }
    }

    [RelayCommand]
    private async Task RestoreBackupFromFileAsync()
    {
        var dlg = new OpenFileDialog
        {
            Title = "Wczytaj kopię zapasową Flow",
            Filter = BackupService.FileDialogFilter,
            InitialDirectory = Directory.Exists(AppPaths.BackupsDir) ? AppPaths.BackupsDir : null
        };
        if (dlg.ShowDialog() != true) return;
        await RestoreFromPathAsync(dlg.FileName);
    }

    [RelayCommand]
    private async Task RestoreSelectedBackupAsync(BackupInfo? info)
    {
        if (info == null) return;
        await RestoreFromPathAsync(info.FilePath);
    }

    private async Task RestoreFromPathAsync(string path)
    {
        try
        {
            var manifest = _services.Backup.ValidateBackup(path);
            var confirmed = FlowConfirmDialog.Confirm(
                "Przywracanie kopii zapasowej",
                $"Czy na pewno wczytać kopię zapasową z pliku:\n{Path.GetFileName(path)}\n\n" +
                $"Data kopii: {manifest.CreatedAtUtc.ToLocalTime():dd.MM.yyyy HH:mm}  •  Załączone pliki: {manifest.AttachedFilesCount}\n\n" +
                "Bieżące dane zostaną nadpisane (wcześniej zostanie zapisana automatyczna kopia bezpieczeństwa).",
                confirmLabel: "Przywróć kopię",
                isDestructive: false);
            if (!confirmed) return;

            await _services.Backup.RestoreBackupAsync(path);
            await LoadAsync();
            _services.RaiseDatabaseRestored();
            _services.Notify("Przywrócono dane z kopii zapasowej.");
        }
        catch (Exception ex)
        {
            _services.Notify("Nie udało się przywrócić kopii: " + ex.Message, isError: true);
        }
    }

    [RelayCommand]
    private void OpenBackupsFolder()
    {
        AppPaths.EnsureDirectories();
        AppServices.OpenWithDefaultApp(AppPaths.BackupsDir);
    }

    [RelayCommand]
    private void DeleteAllBackups()
    {
        AppPaths.EnsureDirectories();
        var files = Directory.EnumerateFiles(AppPaths.BackupsDir, $"*{BackupService.FileExtension}").ToList();
        if (files.Count == 0)
        {
            _services.Notify("Brak kopii zapasowych do usunięcia.");
            return;
        }

        var confirmed = FlowConfirmDialog.Confirm(
            "Usuwanie wszystkich kopii zapasowych",
            $"Czy na pewno usunąć wszystkie kopie zapasowe ({files.Count} szt.) z folderu kopii?\n\nTej operacji nie można cofnąć.",
            confirmLabel: "Usuń wszystkie",
            isDestructive: true);
        if (!confirmed) return;

        foreach (var f in files)
        {
            try { File.Delete(f); } catch { }
        }

        Backups.Clear();
        _services.Notify($"Usunięto {files.Count} kopii zapasowych.");
    }

    [RelayCommand]
    private async Task ClearAllDataAsync()
    {
        var confirmed = FlowConfirmDialog.Confirm(
            "Czyszczenie danych aplikacji",
            "Czy na pewno usunąć WSZYSTKIE dane aplikacji (wyceny, filamenty, drukarki, klientów, ustawienia oraz załączone pliki modeli 3D)?\n\nKopie zapasowe nie zostaną usunięte. Tej operacji nie można cofnąć.",
            confirmLabel: "Wyczyść dane",
            isDestructive: true);
        if (!confirmed) return;

        try
        {
            await using (var ctx = FlowDbContext.Create())
            {
                await ctx.Database.ExecuteSqlRawAsync("""
                    DELETE FROM "QuoteItemAmsUsages";
                    DELETE FROM "FilamentUsages";
                    DELETE FROM "QuoteItems";
                    DELETE FROM "Quotes";
                    DELETE FROM "PrinterAmsUnits";
                    DELETE FROM "PrinterPowerProfiles";
                    DELETE FROM "Printers";
                    DELETE FROM "Filaments";
                    DELETE FROM "Customers";
                    DELETE FROM "QuantityDiscountTiers";
                    DELETE FROM "CompanySettings";
                    """);
            }

            if (Directory.Exists(AppPaths.FilesDir))
            {
                foreach (var file in Directory.EnumerateFiles(AppPaths.FilesDir))
                {
                    try { File.Delete(file); } catch { }
                }
            }

            DatabaseInitializer.Initialize();
            await LoadAsync();
            _services.RaiseDatabaseRestored();
            _services.Notify("Wyczyszczono wszystkie dane aplikacji.");
        }
        catch (Exception ex)
        {
            _services.Notify("Nie udało się wyczyścić danych: " + ex.Message, isError: true);
        }
    }
}
