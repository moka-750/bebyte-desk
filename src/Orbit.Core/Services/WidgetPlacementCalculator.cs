namespace Orbit.Core.Services;

public static class WidgetPlacementCalculator
{
    public static DockPlacement Calculate(
        double workAreaLeft,
        double workAreaTop,
        double workAreaWidth,
        double workAreaHeight,
        double desiredWidth,
        double desiredHeight,
        double margin = 18)
    {
        if (!double.IsFinite(workAreaLeft) ||
            !double.IsFinite(workAreaTop) ||
            !double.IsFinite(workAreaWidth) ||
            !double.IsFinite(workAreaHeight) ||
            !double.IsFinite(desiredWidth) ||
            !double.IsFinite(desiredHeight) ||
            !double.IsFinite(margin) ||
            workAreaWidth <= 0 ||
            workAreaHeight <= 0 ||
            desiredWidth <= 0 ||
            desiredHeight <= 0 ||
            margin < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(workAreaWidth), "Work area and widget dimensions must be finite and positive.");
        }

        var availableWidth = workAreaWidth - margin * 2;
        var availableHeight = workAreaHeight - margin * 2;
        var width = availableWidth > 0
            ? Math.Min(desiredWidth, availableWidth)
            : Math.Min(desiredWidth, workAreaWidth);
        var height = availableHeight > 0
            ? Math.Min(desiredHeight, availableHeight)
            : Math.Min(desiredHeight, workAreaHeight);
        var rightMargin = Math.Min(margin, workAreaWidth - width);
        var bottomMargin = Math.Min(margin, workAreaHeight - height);
        return new DockPlacement(
            workAreaLeft + workAreaWidth - width - rightMargin,
            workAreaTop + workAreaHeight - height - bottomMargin,
            width,
            height);
    }
}
