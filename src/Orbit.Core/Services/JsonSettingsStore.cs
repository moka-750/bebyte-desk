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
        string json;
        try
        {
            json = File.ReadAllText(_filePath);
        }
        catch (FileNotFoundException)
        {
            return new OrbitSettings();
        }
        catch (DirectoryNotFoundException)
        {
            return new OrbitSettings();
        }

        var settings = JsonSerializer.Deserialize<OrbitSettings>(json, SerializerOptions)
            ?? throw new InvalidDataException("Orbit settings file contains no settings object.");
        settings.Validate();
        return settings;
    }

    public string BackupExistingSettings()
    {
        var backupPath = $"{_filePath}.corrupt-{DateTimeOffset.UtcNow:yyyyMMddTHHmmssfffZ}-{Guid.NewGuid():N}.bak";
        try
        {
            File.Copy(_filePath, backupPath, overwrite: false);
        }
        catch (FileNotFoundException exception)
        {
            throw new FileNotFoundException(
                "The settings file to back up does not exist.",
                _filePath,
                exception);
        }
        catch (DirectoryNotFoundException exception)
        {
            throw new FileNotFoundException(
                "The settings file to back up does not exist.",
                _filePath,
                exception);
        }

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
        try
        {
            File.WriteAllText(temporaryPath, json);
            File.Move(temporaryPath, _filePath, overwrite: true);
        }
        catch (Exception saveError) when (
            saveError is IOException or UnauthorizedAccessException)
        {
            try
            {
                File.Delete(temporaryPath);
            }
            catch (Exception cleanupError) when (
                cleanupError is IOException or UnauthorizedAccessException)
            {
                throw new AggregateException(
                    "Settings save failed and its temporary file could not be removed.",
                    saveError,
                    cleanupError);
            }

            throw;
        }
    }
}
