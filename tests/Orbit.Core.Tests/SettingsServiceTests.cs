using Orbit.Core.Services;
using Orbit.Core.Models;
using Xunit;

namespace Orbit.Core.Tests;

public sealed class SettingsServiceTests
{
    [Fact]
    public void JsonSettingsStoreRoundTripsSettings()
    {
        var directory = Path.Combine(Path.GetTempPath(), "Orbit.Tests", Guid.NewGuid().ToString("N"));
        var path = Path.Combine(directory, "settings.json");
        var store = new JsonSettingsStore(path);
        var settings = new OrbitSettings
        {
            EnableControlCenter = false,
            IslandScale = 1.25,
            IslandPosition = IslandPosition.TopRight,
            Theme = OrbitTheme.Light
        };

        store.Save(settings);
        var loaded = store.Load();

        Assert.False(loaded.EnableControlCenter);
        Assert.Equal(1.25, loaded.IslandScale);
        Assert.Equal(IslandPosition.TopRight, loaded.IslandPosition);
        Assert.Equal(OrbitTheme.Light, loaded.Theme);

        Directory.Delete(directory, recursive: true);
    }

    [Fact]
    public void LoadDoesNotTreatAnExistingDirectoryAsMissingSettings()
    {
        var path = Path.Combine(Path.GetTempPath(), "Orbit.Tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(path);

        try
        {
            var store = new JsonSettingsStore(path);
            var exception = Record.Exception(() => store.Load());

            Assert.NotNull(exception);
            Assert.True(exception is IOException or UnauthorizedAccessException);
        }
        finally
        {
            Directory.Delete(path);
        }
    }

    [Fact]
    public void SaveRemovesTemporaryFileWhenReplacingSettingsFails()
    {
        var directory = Path.Combine(Path.GetTempPath(), "Orbit.Tests", Guid.NewGuid().ToString("N"));
        var path = Path.Combine(directory, "settings.json");
        Directory.CreateDirectory(path);

        try
        {
            var store = new JsonSettingsStore(path);
            var exception = Record.Exception(() => store.Save(new OrbitSettings()));

            Assert.NotNull(exception);
            Assert.True(exception is IOException or UnauthorizedAccessException);
            Assert.Empty(Directory.GetFiles(directory, "settings.json.*.tmp"));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void SettingsServicePersistsOnlyValidatedUpdates()
    {
        var path = Path.Combine(Path.GetTempPath(), "Orbit.Tests", $"{Guid.NewGuid():N}.json");
        var store = new JsonSettingsStore(path);
        var service = new SettingsService(store);

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            service.Update(settings => settings.IslandScale = 2.0));
        Assert.Equal(1.0, service.Current.IslandScale);
        Assert.False(File.Exists(path));
    }

    [Fact]
    public void ComponentSettingsCanBeDisabledIndependently()
    {
        var directory = Path.Combine(Path.GetTempPath(), "Orbit.Tests", Guid.NewGuid().ToString("N"));
        var path = Path.Combine(directory, "settings.json");
        try
        {
            var service = new SettingsService(new JsonSettingsStore(path));
            OrbitSettings? published = null;
            service.SettingsChanged += settings => published = settings;

            service.Update(settings => settings.EnableControlCenter = false);

            Assert.False(service.Current.EnableControlCenter);
            Assert.True(service.Current.EnableIsland);
            Assert.True(service.Current.EnableNotifications);
            Assert.False(published!.EnableControlCenter);
            Assert.True(published.EnableIsland);
        }
        finally
        {
            if (Directory.Exists(directory))
            {
                Directory.Delete(directory, recursive: true);
            }
        }
    }

    [Fact]
    public void DockAndWidgetSettingsRoundTripIndependently()
    {
        var path = Path.Combine(Path.GetTempPath(), "Orbit.Tests", $"{Guid.NewGuid():N}.json");
        var store = new JsonSettingsStore(path);
        var service = new SettingsService(store);

        service.Update(settings =>
        {
            settings.EnableDock = false;
            settings.EnableWidgets = false;
            settings.DockPosition = DockPosition.Right;
            settings.DockAutoHide = false;
            settings.DockMonitorDeviceName = @"\\.\DISPLAY2";
            settings.WidgetMonitorDeviceName = @"\\.\DISPLAY3";
            settings.CenterActivationShortcut = "Ctrl+Shift+O";
            settings.PinnedApplications = new List<PinnedApplication>
            {
                new("Explorer", @"C:\Windows\explorer.exe")
            };
        });

        Assert.False(service.Current.EnableDock);
        Assert.False(service.Current.EnableWidgets);
        Assert.Equal(DockPosition.Right, service.Current.DockPosition);
        Assert.False(service.Current.DockAutoHide);
        Assert.Equal(@"\\.\DISPLAY2", service.Current.DockMonitorDeviceName);
        Assert.Equal(@"\\.\DISPLAY3", service.Current.WidgetMonitorDeviceName);
        Assert.Equal("Ctrl+Shift+O", service.Current.CenterActivationShortcut);
        Assert.Single(service.Current.PinnedApplications);

        File.Delete(path);
    }

    [Fact]
    public void CorruptSettingsCanBeBackedUpBeforeDefaultsReplaceThem()
    {
        var directory = Path.Combine(Path.GetTempPath(), "Orbit.Tests", Guid.NewGuid().ToString("N"));
        var path = Path.Combine(directory, "settings.json");
        const string corruptJson = "{ invalid settings";
        Directory.CreateDirectory(directory);
        File.WriteAllText(path, corruptJson);
        var store = new JsonSettingsStore(path);

        try
        {
            Assert.Throws<System.Text.Json.JsonException>(() => store.Load());

            var backupPath = store.BackupExistingSettings();
            Assert.Equal(corruptJson, File.ReadAllText(backupPath));
            Assert.Equal(corruptJson, File.ReadAllText(path));

            store.Save(new OrbitSettings());

            Assert.Equal(1, store.Load().SettingsSchemaVersion);
            Assert.Equal(corruptJson, File.ReadAllText(backupPath));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void CorruptSettingsBackupFailsClearlyWhenNoFileExists()
    {
        var path = Path.Combine(Path.GetTempPath(), "Orbit.Tests", $"{Guid.NewGuid():N}.json");
        var store = new JsonSettingsStore(path);

        Assert.Throws<FileNotFoundException>(() => store.BackupExistingSettings());
    }
}
