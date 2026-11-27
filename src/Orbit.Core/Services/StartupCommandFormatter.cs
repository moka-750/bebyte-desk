namespace Orbit.Core.Services;

public static class StartupCommandFormatter
{
    public static string Format(string processPath, string? assemblyPath = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(processPath);
        ValidatePath(processPath, nameof(processPath));

        var executableName = Path.GetFileNameWithoutExtension(processPath.Replace('\\', '/'));
        if (string.Equals(executableName, "dotnet", StringComparison.OrdinalIgnoreCase))
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(assemblyPath);
            ValidatePath(assemblyPath, nameof(assemblyPath));
            return $"{Quote(processPath)} {Quote(assemblyPath)}";
        }

        return Quote(processPath);
    }

    private static void ValidatePath(string path, string parameterName)
    {
        if (path.Contains('"'))
        {
            throw new ArgumentException("Executable paths cannot contain quotation marks.", parameterName);
        }
    }

    private static string Quote(string path) => $"\"{path}\"";
}
