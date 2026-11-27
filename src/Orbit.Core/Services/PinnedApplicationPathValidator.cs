namespace Orbit.Core.Services;

public static class PinnedApplicationPathValidator
{
    public static string ValidateAndNormalize(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        if (!Path.IsPathFullyQualified(path))
        {
            throw new ArgumentException("Pinned application path must be fully qualified.", nameof(path));
        }

        var extension = Path.GetExtension(path);
        if (!string.Equals(extension, ".exe", StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(extension, ".lnk", StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException("Pinned applications must be executable files or Windows shortcuts.", nameof(path));
        }

        var fullPath = Path.GetFullPath(path);
        if (!File.Exists(fullPath))
        {
            throw new FileNotFoundException("The pinned application file does not exist.", fullPath);
        }

        return fullPath;
    }
}
