using Orbit.Core.Models;
using Orbit.Core.Services;
using Xunit;

namespace Orbit.Core.Tests;

public sealed class DockAndPinnedApplicationTests
{
    [Theory]
    [InlineData(DockPosition.Bottom)]
    [InlineData(DockPosition.Left)]
    [InlineData(DockPosition.Right)]
    public void DockPlacementStaysWithinWorkArea(DockPosition position)
    {
        const double left = 120;
        const double top = 40;
        const double width = 900;
        const double height = 600;

        var placement = DockPlacementCalculator.Calculate(
            left,
            top,
            width,
            height,
            pinnedApplicationCount: 12,
            position);

        Assert.True(placement.Left >= left);
        Assert.True(placement.Top >= top);
        Assert.True(placement.Left + placement.Width <= left + width);
        Assert.True(placement.Top + placement.Height <= top + height);
    }

    [Fact]
    public void DockPlacementRejectsInvalidWorkArea()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            DockPlacementCalculator.Calculate(0, 0, 0, 600, 0, DockPosition.Bottom));
    }

    [Theory]
    [InlineData(DockPosition.Bottom)]
    [InlineData(DockPosition.Left)]
    [InlineData(DockPosition.Right)]
    public void DockPlacementRemainsWithinTinyWorkAreaWhenMarginIsOversized(DockPosition position)
    {
        var placement = DockPlacementCalculator.Calculate(
            -20,
            10,
            20,
            16,
            3,
            position,
            edgeMargin: 100);

        Assert.True(placement.Left >= -20);
        Assert.True(placement.Top >= 10);
        Assert.True(placement.Left + placement.Width <= 0);
        Assert.True(placement.Top + placement.Height <= 26);
    }

    [Fact]
    public void PinnedApplicationPathValidatorRequiresExistingExecutableOrShortcut()
    {
        var directory = Path.Combine(Path.GetTempPath(), "Orbit.Tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        var executable = Path.Combine(directory, "local-app.exe");
        var textFile = Path.Combine(directory, "not-an-app.txt");
        File.WriteAllText(executable, string.Empty);
        File.WriteAllText(textFile, string.Empty);

        try
        {
            Assert.Equal(Path.GetFullPath(executable), PinnedApplicationPathValidator.ValidateAndNormalize(executable));
            Assert.Throws<ArgumentException>(() => PinnedApplicationPathValidator.ValidateAndNormalize(textFile));
            Assert.Throws<FileNotFoundException>(() =>
                PinnedApplicationPathValidator.ValidateAndNormalize(Path.Combine(directory, "missing.exe")));
            Assert.Throws<ArgumentException>(() => PinnedApplicationPathValidator.ValidateAndNormalize("relative.exe"));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void WidgetPlacementFitsWithinNormalAndSmallWorkAreas()
    {
        var normal = WidgetPlacementCalculator.Calculate(-800, 20, 800, 600, 300, 180);
        Assert.Equal(-318, normal.Left);
        Assert.Equal(422, normal.Top);
        Assert.Equal(300, normal.Width);
        Assert.Equal(180, normal.Height);

        var small = WidgetPlacementCalculator.Calculate(0, 0, 200, 120, 300, 180);
        Assert.Equal(18, small.Left);
        Assert.Equal(18, small.Top);
        Assert.Equal(164, small.Width);
        Assert.Equal(84, small.Height);
    }

    [Fact]
    public void WidgetPlacementRemainsWithinTinyWorkAreaWhenMarginIsOversized()
    {
        var placement = WidgetPlacementCalculator.Calculate(-20, 10, 20, 16, 300, 180, margin: 100);

        Assert.Equal(-20, placement.Left);
        Assert.Equal(10, placement.Top);
        Assert.Equal(20, placement.Width);
        Assert.Equal(16, placement.Height);
    }

    [Theory]
    [InlineData(IslandPosition.TopCenter)]
    [InlineData(IslandPosition.TopLeft)]
    [InlineData(IslandPosition.TopRight)]
    public void IslandPlacementFitsWorkAreaAndReducesScaleForSmallScreens(IslandPosition position)
    {
        var placement = IslandPlacementCalculator.Calculate(
            -320,
            12,
            320,
            200,
            requestedScale: 1.5,
            isExpanded: true,
            position);

        Assert.True(placement.Left >= -320);
        Assert.True(placement.Top >= 12);
        Assert.True(placement.Left + placement.Width <= 0);
        Assert.True(placement.Top + placement.Height <= 212);
        Assert.True(placement.Scale < 1.5);
    }

    [Theory]
    [InlineData("Alt+C", 1, 'C')]
    [InlineData("Ctrl+Shift+7", 6, '7')]
    [InlineData("Win+Control+O", 10, 'O')]
    public void HotKeyShortcutParserParsesSupportedCombinations(
        string shortcut,
        uint expectedModifiers,
        char expectedKey)
    {
        Assert.True(HotKeyShortcutParser.TryParse(shortcut, out var combination));
        Assert.Equal(expectedModifiers, combination.Modifiers);
        Assert.Equal((uint)expectedKey, combination.VirtualKey);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("C")]
    [InlineData("Alt++C")]
    [InlineData("Alt+Mystery+C")]
    [InlineData("Alt+Alt+C")]
    [InlineData("Alt+F1")]
    [InlineData("+C")]
    public void HotKeyShortcutParserRejectsMalformedOrUnsupportedShortcuts(string? shortcut)
    {
        Assert.False(HotKeyShortcutParser.TryParse(shortcut, out _));
    }

    [Theory]
    [InlineData(@"C:\Program Files\Orbit\Orbit.exe", null, "\"C:\\Program Files\\Orbit\\Orbit.exe\"")]
    [InlineData(@"C:\Program Files\dotnet\dotnet.exe", @"C:\Orbit Desktop\Orbit.App.dll",
        "\"C:\\Program Files\\dotnet\\dotnet.exe\" \"C:\\Orbit Desktop\\Orbit.App.dll\"")]
    public void StartupCommandFormatterQuotesExecutableAndAssemblyPaths(
        string processPath,
        string? assemblyPath,
        string expected)
    {
        Assert.Equal(expected, StartupCommandFormatter.Format(processPath, assemblyPath));
    }

    [Fact]
    public void StartupCommandFormatterRejectsDotnetWithoutAssemblyPath()
    {
        Assert.Throws<ArgumentNullException>(() =>
            StartupCommandFormatter.Format(@"C:\Program Files\dotnet\dotnet.exe"));
    }
}
