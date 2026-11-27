using System.Reflection;
using System.IO;
using Microsoft.Win32;
using Orbit.Core.Services;

namespace Orbit.App.Integrations;

public sealed class WindowsStartupManager
{
    private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string RunValueName = "OrbitDesktop";

    public void Apply(bool enabled)
    {
        if (!enabled)
        {
            using var existingKey = Registry.CurrentUser.OpenSubKey(RunKeyPath, writable: true);
            existingKey?.DeleteValue(RunValueName, throwOnMissingValue: false);
            return;
        }

        using var runKey = Registry.CurrentUser.CreateSubKey(RunKeyPath, writable: true)
            ?? throw new InvalidOperationException("Could not open the current-user startup registry key.");
        runKey.SetValue(RunValueName, GetStartupCommand(), RegistryValueKind.String);
    }

    public bool IsEnabled()
    {
        return ReadCommand() is not null;
    }

    public bool IsCurrentCommand()
    {
        var command = ReadCommand();
        return command is not null &&
            string.Equals(command, GetStartupCommand(), StringComparison.OrdinalIgnoreCase);
    }

    private static string? ReadCommand()
    {
        using var runKey = Registry.CurrentUser.OpenSubKey(RunKeyPath, writable: false);
        var value = runKey?.GetValue(RunValueName, null, RegistryValueOptions.DoNotExpandEnvironmentNames);
        if (value is null)
        {
            return null;
        }

        if (value is not string command || string.IsNullOrWhiteSpace(command))
        {
            throw new InvalidDataException("The Orbit startup registry value is not a valid command.");
        }

        return command;
    }

    private static string GetStartupCommand()
    {
        var processPath = Environment.ProcessPath
            ?? throw new InvalidOperationException("Could not determine the Orbit executable path.");
        var executableName = Path.GetFileNameWithoutExtension(processPath);
        if (string.Equals(executableName, "dotnet", StringComparison.OrdinalIgnoreCase))
        {
            var assemblyName = Assembly.GetEntryAssembly()?.GetName().Name;
            if (string.IsNullOrWhiteSpace(assemblyName))
            {
                throw new InvalidOperationException("Could not determine the Orbit assembly name.");
            }

            var assemblyPath = Path.Combine(AppContext.BaseDirectory, $"{assemblyName}.dll");
            if (!File.Exists(assemblyPath))
            {
                throw new FileNotFoundException("Could not locate the Orbit application assembly.", assemblyPath);
            }

            return StartupCommandFormatter.Format(processPath, assemblyPath);
        }

        return StartupCommandFormatter.Format(processPath);
    }
}
