using System;
using System.Drawing;

namespace InfoTech.Settings;

/// <summary>
/// Cálculos puros da posição do widget. Mantém o comportamento previsível entre monitores
/// sem consultar o Windows repetidamente.
/// </summary>
internal static class WidgetPositioning
{
    public const int EdgeMargin = 16;
    public const int SnapDistance = 48;

    public static Point GetDefaultLocation(Rectangle area, Size widgetSize) =>
        new(area.Right - widgetSize.Width - EdgeMargin, area.Top + EdgeMargin);

    public static Point GetRelativeLocation(Rectangle screenBounds, Size widgetSize, double relativeX, double relativeY)
    {
        GetSafeRange(screenBounds, widgetSize, out int left, out int top, out int horizontalRange, out int verticalRange);
        return new Point(
            left + (int)Math.Round(Math.Clamp(relativeX, 0, 1) * horizontalRange),
            top + (int)Math.Round(Math.Clamp(relativeY, 0, 1) * verticalRange));
    }

    public static (double X, double Y) GetRelativePosition(Rectangle screenBounds, Size widgetSize, Point location)
    {
        GetSafeRange(screenBounds, widgetSize, out int left, out int top, out int horizontalRange, out int verticalRange);
        double x = horizontalRange == 0 ? 0 : (location.X - left) / (double)horizontalRange;
        double y = verticalRange == 0 ? 0 : (location.Y - top) / (double)verticalRange;
        return (Math.Clamp(x, 0, 1), Math.Clamp(y, 0, 1));
    }

    /// <summary>Impede que qualquer parte do widget fique para fora da área segura do monitor.</summary>
    public static Point ClampToVisibleArea(Rectangle screenBounds, Size widgetSize, Point location)
    {
        GetSafeRange(screenBounds, widgetSize, out int left, out int top, out int horizontalRange, out int verticalRange);
        return new Point(
            Math.Clamp(location.X, left, left + horizontalRange),
            Math.Clamp(location.Y, top, top + verticalRange));
    }

    public static Point GetCornerLocation(Rectangle screenBounds, Size widgetSize, string anchor)
    {
        GetSafeRange(screenBounds, widgetSize, out int left, out int top, out int horizontalRange, out int verticalRange);

        return anchor switch
        {
            "topLeft" => new Point(left, top),
            "bottomLeft" => new Point(left, top + verticalRange),
            "bottomRight" => new Point(left + horizontalRange, top + verticalRange),
            _ => new Point(left + horizontalRange, top),
        };
    }

    public static bool TrySnapToCorner(Rectangle screenBounds, Size widgetSize, Point location, out Point snappedLocation, out string? anchor)
    {
        string[] anchors = ["topLeft", "topRight", "bottomLeft", "bottomRight"];
        int shortestDistance = int.MaxValue;
        Point closest = location;
        string? closestAnchor = null;

        foreach (string candidate in anchors)
        {
            Point corner = GetCornerLocation(screenBounds, widgetSize, candidate);
            int distance = Math.Max(Math.Abs(location.X - corner.X), Math.Abs(location.Y - corner.Y));
            if (distance < shortestDistance)
            {
                shortestDistance = distance;
                closest = corner;
                closestAnchor = candidate;
            }
        }

        if (shortestDistance <= SnapDistance)
        {
            snappedLocation = closest;
            anchor = closestAnchor;
            return true;
        }

        snappedLocation = location;
        anchor = null;
        return false;
    }

    public static bool IsValidAnchor(string? anchor) => anchor is "topLeft" or "topRight" or "bottomLeft" or "bottomRight";

    private static void GetSafeRange(Rectangle screenBounds, Size widgetSize, out int left, out int top, out int horizontalRange, out int verticalRange)
    {
        int rawHorizontalRange = Math.Max(0, screenBounds.Width - widgetSize.Width);
        int rawVerticalRange = Math.Max(0, screenBounds.Height - widgetSize.Height);
        int horizontalInset = Math.Min(EdgeMargin, rawHorizontalRange / 2);
        int verticalInset = Math.Min(EdgeMargin, rawVerticalRange / 2);
        left = screenBounds.Left + horizontalInset;
        top = screenBounds.Top + verticalInset;
        horizontalRange = rawHorizontalRange - horizontalInset * 2;
        verticalRange = rawVerticalRange - verticalInset * 2;
    }
}
