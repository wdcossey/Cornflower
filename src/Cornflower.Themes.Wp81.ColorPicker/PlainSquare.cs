using Avalonia;
using Avalonia.Controls;

namespace Cornflower.Themes.Wp81.ColorPicker;

/// <summary>
/// A panel that is a square, as wide as it is tall, its children laid over each other across it: the side is the room
/// it is given across, or, where one way is unbounded (a page that scrolls up and down, a row that grows sideways), the
/// room the other way, and its children are laid out in a square centred in it. So a swatch in the palette's grid is as tall as its column is wide, the spectrum is as tall as
/// it is wide in a page that scrolls, and the previewer's accent cells are as wide as the previewer is tall. With no
/// bound either way it is as large as its largest child.
/// </summary>
internal sealed class PlainSquare : Panel
{
    protected override Size MeasureOverride(Size availableSize)
    {
        var side = Side(availableSize);
        if (double.IsInfinity(side))
        {
            var largest = 0d;
            foreach (var child in Children)
            {
                child.Measure(availableSize);
                largest = Math.Max(largest, Math.Max(child.DesiredSize.Width, child.DesiredSize.Height));
            }

            return new Size(largest, largest);
        }

        foreach (var child in Children)
            child.Measure(new Size(side, side));
        return new Size(side, side);
    }

    // Its children in a square centred in what it is given, so they stay square when a parent arranges it otherwise (a
    // DockPanel gives a docked cell the whole height, though the cell measured itself smaller).
    protected override Size ArrangeOverride(Size finalSize)
    {
        var side = Math.Min(finalSize.Width, finalSize.Height);
        var square = new Rect((finalSize.Width - side) / 2, (finalSize.Height - side) / 2, side, side);
        foreach (var child in Children)
            child.Arrange(square);
        return finalSize;
    }

    private static double Side(Size available) =>
        double.IsInfinity(available.Width) ? available.Height
        : double.IsInfinity(available.Height) ? available.Width
        : Math.Min(available.Width, available.Height);
}
