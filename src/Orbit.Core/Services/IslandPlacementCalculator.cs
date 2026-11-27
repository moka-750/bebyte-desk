using Orbit.Core.Models;

namespace Orbit.Core.Services;

public readonly record struct IslandPlacement(double Left, double Top, double Width, double Height, double Scale);

public static class IslandPlacementCalculator
{
    public static IslandPlacement Calculate(
        double workAreaLeft,
        double workAreaTop,
        double workAreaWidth,
        double workAreaHeight,
        double requestedScale,
        bool isExpanded,
        IslandPosition position,
        double edgeMargin = 8)
    {
        if (!double.IsFinite(workAreaLeft) ||
            !double.IsFinite(workAreaTop) ||
            !double.IsFinite(workAreaWidth) ||
            !double.IsFinite(workAreaHeight) ||
            !double.IsFinite(requestedScale) ||
            !double.IsFinite(edgeMargin) ||
            workAreaWidth <= 0 ||
            workAreaHeight <= 0 ||
            requestedScale <= 0 ||
            edgeMargin < 0 ||
            !Enum.IsDefined(position))
        {
            throw new ArgumentOutOfRangeException(nameof(workAreaWidth), "Island placement inputs must be finite and positive.");
        }

        const double baseWidth = 430;
        var baseHeight = isExpanded ? 260 : 92;
        var horizontalMargin = Math.Min(edgeMargin, (workAreaWidth - Math.Min(1, workAreaWidth)) / 2);
        var verticalMargin = Math.Min(edgeMargin, (workAreaHeight - Math.Min(1, workAreaHeight)) / 2);
        var availableWidth = workAreaWidth - horizontalMargin * 2;
        var availableHeight = workAreaHeight - verticalMargin * 2;
        var scale = Math.Min(
            requestedScale,
            Math.Min(availableWidth / baseWidth, availableHeight / baseHeight));
        var width = baseWidth * scale;
        var height = baseHeight * scale;
        var left = position switch
        {
            IslandPosition.TopLeft => workAreaLeft + horizontalMargin,
            IslandPosition.TopRight => workAreaLeft + workAreaWidth - width - horizontalMargin,
            _ => workAreaLeft + (workAreaWidth - width) / 2
        };

        return new IslandPlacement(left, workAreaTop + verticalMargin, width, height, scale);
    }
}
