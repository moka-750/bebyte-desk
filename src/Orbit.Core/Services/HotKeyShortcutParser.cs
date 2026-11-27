namespace Orbit.Core.Services;

public readonly record struct HotKeyCombination(uint Modifiers, uint VirtualKey);

public static class HotKeyShortcutParser
{
    private const uint Alt = 0x0001;
    private const uint Control = 0x0002;
    private const uint Shift = 0x0004;
    private const uint Windows = 0x0008;

    public static bool TryParse(string? shortcut, out HotKeyCombination combination)
    {
        combination = default;
        if (string.IsNullOrWhiteSpace(shortcut))
        {
            return false;
        }

        var parts = shortcut.Split('+').Select(part => part.Trim()).ToArray();
        if (parts.Length < 2 || parts.Any(string.IsNullOrWhiteSpace))
        {
            return false;
        }

        uint modifiers = 0;
        foreach (var part in parts[..^1])
        {
            var modifier = part.ToUpperInvariant() switch
            {
                "ALT" => Alt,
                "CTRL" or "CONTROL" => Control,
                "SHIFT" => Shift,
                "WIN" or "WINDOWS" => Windows,
                _ => 0u
            };

            if (modifier == 0 || (modifiers & modifier) != 0)
            {
                return false;
            }

            modifiers |= modifier;
        }

        var key = parts[^1];
        if (key.Length != 1)
        {
            return false;
        }

        var character = char.ToUpperInvariant(key[0]);
        if (character is < 'A' or > 'Z' && character is < '0' or > '9')
        {
            return false;
        }

        combination = new HotKeyCombination(modifiers, character);
        return true;
    }
}
