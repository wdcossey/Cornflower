using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Threading;
using Cornflower.Controls;

namespace Cornflower.Tests.Controls;

/// <summary>
/// A plain control in a Hub section partly in view (#304, #313): a 120-wide first section, then the control's section,
/// its start 120 into the 450 view, the Hub's entrance over, as #304's DataGrid test builds its own. The plain TreeView's
/// and TableView's Hub tests use it.
/// </summary>
internal sealed class PlainHubScene : IDisposable
{
    private readonly TestClock _clock = new();
    private int _time = 2000;

    public PlainHubScene(Control control)
    {
        Hub = new Hub { Header = "hub" };
        Hub.Sections.Add(new HubSection
        {
            Header = "first",
            Width = 120,
            ContentTemplate = new FuncDataTemplate<object?>((_, _) => new TextBlock { Text = "first" }),
        });
        Hub.Sections.Add(new HubSection { Header = "control", ContentTemplate = new FuncDataTemplate<object?>((_, _) => control) });
        Scene = new Scene(Hub);
        Hub.Entrance.Finish();
        _clock.At(_time);
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(120, Start, 0.01);
    }

    public Scene Scene { get; }

    public Hub Hub { get; }

    /// <summary>Where the control's section starts in the window.</summary>
    public double Start => Hub.Sections[1].TranslatePoint(default, Scene.Window)!.Value.X;

    /// <summary>A tap by <paramref name="pointer"/> ("touch" or "mouse") at x 400 across the middle of <paramref name="row"/>, then two seconds.</summary>
    public void Tap(Visual row, string pointer)
    {
        var at = new Point(400, row.TranslatePoint(new Point(0, row.Bounds.Height / 2), Scene.Window)!.Value.Y);
        if (pointer == "touch")
        {
            var touch = Scene.Window.TouchBegin(at);
            Dispatcher.UIThread.RunJobs();
            Scene.Window.TouchEnd(touch, at);
        }
        else
        {
            Scene.Window.MouseDown(at, MouseButton.Left);
            Dispatcher.UIThread.RunJobs();
            Scene.Window.MouseUp(at, MouseButton.Left);
        }

        Dispatcher.UIThread.RunJobs();
        Wait();
    }

    /// <summary>Two seconds on the clock, long enough for any snap of the Hub to end.</summary>
    public void Wait()
    {
        for (var end = _time + 2000; _time < end;)
        {
            _time += 100;
            _clock.At(_time);
            Dispatcher.UIThread.RunJobs();
        }
    }

    public void Dispose()
    {
        Scene.Dispose();
        _clock.Dispose();
    }
}
