using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Cornflower.Sample;
using Cornflower.Sample.Pages;

namespace Cornflower.Tests.Sample;

/// <summary>
/// The sample's plain data grid page (#243): it brings the DataGrid's theme itself, opens at its top with nothing
/// focused though its grid's selected row is below the fold, shows the selected row in its line, at load and once
/// another is selected with the page still, and its light copy is grouped and scrolls inside itself.
/// </summary>
public class PlainDataGridPageTests
{
    private static void Wait(int ms = 400)
    {
        var frame = new DispatcherFrame();
        DispatcherTimer.RunOnce(() => frame.Continue = false, TimeSpan.FromMilliseconds(ms));
        Dispatcher.UIThread.PushFrame(frame);
    }

    [AvaloniaFact]
    public void The_Page_Opens_At_Its_Top_Though_Its_Selection_Is_Below_The_Fold()
    {
        var page = new PlainDataGridPage();
        using var scene = new Scene(page, height: 400);
        Wait();

        Assert.Equal("plain data grid", page.FindControl<SamplePageHeader>("Header")!.Title);
        var scroller = page.FindControl<ScrollViewer>("Scroller")!;
        var songs = page.FindControl<DataGrid>("Songs")!;
        Assert.Equal(14, songs.SelectedIndex);
        // Themed by the page's own Wp81DataGridTheme: the plain row, 57.5 at the least.
        var row = songs.GetVisualDescendants().OfType<DataGridRow>().First(r => r.Index == 14);
        Assert.Contains(row.GetVisualChildren().OfType<Border>(), border => border.Name == "PART_Row");
        Assert.True(row.TranslatePoint(default, scroller)!.Value.Y > scroller.Viewport.Height, "the selected row isn't below the fold");
        Assert.Equal(default, scroller.Offset);
        Assert.Null(Assert.IsAssignableFrom<IFocusManager>(scene.Window.FocusManager).GetFocusedElement());

        var light = page.FindControl<DataGrid>("LightSongs")!;
        var first = light.GetVisualDescendants().OfType<DataGridRowGroupHeader>().First(header => header.IsVisible);
        Assert.Contains(first.GetVisualDescendants().OfType<TextBlock>(), text => text.Name == "KeyText" && text.Text == "the tides");
        var bar = light.GetVisualDescendants().OfType<Avalonia.Controls.Primitives.ScrollBar>().First(b => b.Name == "PART_VerticalScrollbar");
        Assert.True(bar.IsVisible && bar.Maximum > 0, "the light grid doesn't scroll inside itself");
    }

    [AvaloniaFact]
    public void The_Line_Shows_The_Selected_Row()
    {
        var page = new PlainDataGridPage();
        using var scene = new Scene(page);
        Wait();

        var line = page.FindControl<TextBlock>("Selection")!;
        Assert.Equal("selected: blue hour", line.Text);

        page.FindControl<DataGrid>("Songs")!.SelectedIndex = 18;
        Wait();
        Assert.Equal("selected: last train", line.Text);
        Assert.Equal(default, page.FindControl<ScrollViewer>("Scroller")!.Offset);
    }
}
