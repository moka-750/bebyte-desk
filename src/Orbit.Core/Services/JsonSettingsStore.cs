using System.Text.Json;
using System.Text.Json.Serialization;
using Orbit.Core.Models;

namespace Orbit.Core.Services;

public sealed class JsonSettingsStore : ISettingsStore
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly string _filePath;

    public JsonSettingsStore(string? filePath = null)
    {
        _filePath = filePath ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Orbit Desktop",
            "settings.json");
    }

    public OrbitSettings Load()
    {
        if (!File.Exists(_filePath))
        {
            return new OrbitSettings();
        }

        var json = File.ReadAllText(_filePath);
        var settings = JsonSerializer.Deserialize<OrbitSettings>(json, SerializerOptions)
            ?? throw new InvalidDataException("Orbit settings file contains no settings object.");
        settings.Validate();
        return settings;
    }

    public string BackupExistingSettings()
    {
        if (!File.Exists(_filePath))
        {
            throw new FileNotFoundException("The settings file to back up does not exist.", _filePath);
        }

        var backupPath = $"{_filePath}.corrupt-{DateTimeOffset.UtcNow:yyyyMMddTHHmmssfffZ}-{Guid.NewGuid():N}.bak";
        File.Copy(_filePath, backupPath, overwrite: false);
        return backupPath;
    }

    public void Save(OrbitSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        settings.Validate();

        var directory = Path.GetDirectoryName(_filePath)
            ?? throw new InvalidOperationException("The settings file path must have a parent directory.");
        Directory.CreateDirectory(directory);

        var temporaryPath = $"{_filePath}.{Guid.NewGuid():N}.tmp";
        var json = JsonSerializer.Serialize(settings, SerializerOptions);
        File.WriteAllText(temporaryPath, json);
        File.Move(temporaryPath, _filePath, overwrite: true);
    }
}
