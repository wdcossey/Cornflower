using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;

namespace Cornflower.Tests.Harness;

/// <summary>NoHolds: a touch held past Avalonia's hold wait (300 ms), for 600 ms of real time, raises no hold under the root it is on.</summary>
public class NoHoldsTests
{
    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_Touch_Held_Past_The_Holds_Wait_Is_No_Hold_Under_NoHolds(bool noHolds)
    {
        var target = new Border { Width = 200, Height = 100, Background = Avalonia.Media.Brushes.Transparent };
        var root = new StackPanel { Children = { target } };
        if (noHolds)
        {
            NoHolds.On(root);
        }

        using var scene = new Scene(root);
        var held = false;
        target.AddHandler(InputElement.HoldingEvent, (_, e) => held |= e.HoldingState == HoldingState.Started, RoutingStrategies.Bubble, handledEventsToo: true);
        var at = target.TranslatePoint(new Point(100, 50), scene.Window)!.Value;

        var touch = scene.Window.TouchBegin(at);
        var frame = new DispatcherFrame();
        var watch = System.Diagnostics.Stopwatch.StartNew();
        var poll = new DispatcherTimer(TimeSpan.FromMilliseconds(5), DispatcherPriority.Background, (_, _) =>
        {
            if (held || watch.ElapsedMilliseconds > 600)
            {
                frame.Continue = false;
            }
        });
        poll.Start();
        Dispatcher.UIThread.PushFrame(frame);
        poll.Stop();
        scene.Window.TouchEnd(touch, at);

        Assert.Equal(!noHolds, held);
    }
}
