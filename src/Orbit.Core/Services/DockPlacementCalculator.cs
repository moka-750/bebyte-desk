using Orbit.Core.Models;

namespace Orbit.Core.Services;

public readonly record struct DockPlacement(double Left, double Top, double Width, double Height);

public static class DockPlacementCalculator
{
    public static DockPlacement Calculate(
        double workAreaLeft,
        double workAreaTop,
        double workAreaWidth,
        double workAreaHeight,
        int pinnedApplicationCount,
        DockPosition position,
        double edgeMargin = 8)
    {
        if (!double.IsFinite(workAreaLeft) ||
            !double.IsFinite(workAreaTop) ||
            !double.IsFinite(workAreaWidth) ||
            !double.IsFinite(workAreaHeight) ||
            workAreaWidth <= 0 ||
            workAreaHeight <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(workAreaWidth), "Work area dimensions must be finite and positive.");
        }

        if (pinnedApplicationCount < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(pinnedApplicationCount));
        }

        if (edgeMargin < 0 || !double.IsFinite(edgeMargin))
        {
            throw new ArgumentOutOfRangeException(nameof(edgeMargin));
        }

        var minimumVisibleWidth = Math.Min(1, workAreaWidth);
        var minimumVisibleHeight = Math.Min(1, workAreaHeight);
        var horizontalMargin = Math.Min(edgeMargin, (workAreaWidth - minimumVisibleWidth) / 2);
        var verticalMargin = Math.Min(edgeMargin, (workAreaHeight - minimumVisibleHeight) / 2);
        var usableWidth = workAreaWidth - horizontalMargin * 2;
        var usableHeight = workAreaHeight - verticalMargin * 2;
        return position switch
        {
            DockPosition.Bottom => CalculateBottom(),
            DockPosition.Left => CalculateSide(left: true),
            DockPosition.Right => CalculateSide(left: false),
            _ => throw new ArgumentOutOfRangeException(nameof(position))
        };

        DockPlacement CalculateBottom()
        {
            var width = Math.Min(Math.Max(520, pinnedApplicationCount * 66d + 120), usableWidth);
            var height = Math.Min(84, usableHeight);
            return new DockPlacement(
                workAreaLeft + (workAreaWidth - width) / 2,
                workAreaTop + workAreaHeight - height - verticalMargin,
                width,
                height);
        }

        DockPlacement CalculateSide(bool left)
        {
            var width = Math.Min(84, usableWidth);
            var height = Math.Min(Math.Max(84, pinnedApplicationCount * 66d + 16), usableHeight);
            return new DockPlacement(
                left
                    ? workAreaLeft + horizontalMargin
                    : workAreaLeft + workAreaWidth - width - horizontalMargin,
                workAreaTop + (workAreaHeight - height) / 2,
                width,
                height);
        }
    }
}
