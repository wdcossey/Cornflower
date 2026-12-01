using Avalonia.Headless.XUnit;
using Cornflower.Controls;

namespace Cornflower.Tests.Behaviours;

/// <summary>
/// <see cref="CornflowerConfig"/> itself: the phone's defaults, the speeds it takes, which speed an area runs at, and
/// <see cref="CornflowerClock"/>'s scaling of a motion's time. That each setting reaches its motions is held beside each
/// motion's own tests (the popup host, the MenuFlyout, the page transitions, the tilt, the Pivot, the Hub, the AppBar,
/// the ToggleSwitch, the ListView).
/// </summary>
public class CornflowerConfigTests
{
    private static readonly MotionArea[] Areas = Enum.GetValues<MotionArea>();

    [AvaloniaFact]
    public void The_Defaults_Are_The_Phones()
    {
        using var config = new ConfigScope();
        Assert.True(CornflowerConfig.Animated);
        Assert.Equal(1, CornflowerConfig.MotionSpeed);
        Assert.Null(CornflowerConfig.PopupSpeed);
        Assert.Null(CornflowerConfig.PageSpeed);
        Assert.Null(CornflowerConfig.TiltSpeed);
        Assert.Null(CornflowerConfig.PivotAndHubSpeed);
        Assert.Null(CornflowerConfig.ControlSpeed);
        Assert.False(CornflowerConfig.Deviations.MenuFlyoutSingleStepOpen);
        Assert.False(CornflowerConfig.ContextMenuUnfolds);                   // not the phone's: it had no ContextMenu
        Assert.Equal(TimeSpan.FromMilliseconds(300), CornflowerConfig.KeyboardPanSlide);
        Assert.All(Areas, area => Assert.Equal(1, CornflowerConfig.SpeedOf(area)));
    }

    [AvaloniaFact]
    public void An_Area_Runs_At_Its_Own_Speed_Else_MotionSpeed_And_Off_At_No_Motion()
    {
        using var config = new ConfigScope();
        CornflowerConfig.MotionSpeed = 2;
        Assert.All(Areas, area => Assert.Equal(2, CornflowerConfig.SpeedOf(area)));

        CornflowerConfig.PopupSpeed = 0.5;
        CornflowerConfig.PageSpeed = 3;
        CornflowerConfig.TiltSpeed = 4;
        CornflowerConfig.PivotAndHubSpeed = 5;
        CornflowerConfig.ControlSpeed = 6;
        Assert.Equal(0.5, CornflowerConfig.SpeedOf(MotionArea.Popup));
        Assert.Equal(3, CornflowerConfig.SpeedOf(MotionArea.Page));
        Assert.Equal(4, CornflowerConfig.SpeedOf(MotionArea.Tilt));
        Assert.Equal(5, CornflowerConfig.SpeedOf(MotionArea.PivotAndHub));
        Assert.Equal(6, CornflowerConfig.SpeedOf(MotionArea.Control));

        CornflowerConfig.Animated = false;
        Assert.All(Areas, area => Assert.Equal(CornflowerConfig.NoMotion, CornflowerConfig.SpeedOf(area)));
    }

    // The keyboard pan's slide is a time of its own, any time, 0 or less turning it off; Reset brings back the phone's.
    [AvaloniaFact]
    public void Reset_Brings_Back_The_Phones_Keyboard_Pan_Slide()
    {
        using var config = new ConfigScope();
        CornflowerConfig.KeyboardPanSlide = TimeSpan.FromMilliseconds(-5);
        Assert.Equal(TimeSpan.FromMilliseconds(-5), CornflowerConfig.KeyboardPanSlide);

        CornflowerConfig.Reset();

        Assert.Equal(TimeSpan.FromMilliseconds(300), CornflowerConfig.KeyboardPanSlide);
    }

    // ContextMenuUnfolds is the app's to set, and Reset turns it off again: the plain ContextMenu opening at once.
    [AvaloniaFact]
    public void Reset_Turns_ContextMenuUnfolds_Off()
    {
        using var config = new ConfigScope();
        CornflowerConfig.ContextMenuUnfolds = true;
        Assert.True(CornflowerConfig.ContextMenuUnfolds);

        CornflowerConfig.Reset();

        Assert.False(CornflowerConfig.ContextMenuUnfolds);
    }

    [AvaloniaTheory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    public void A_Speed_Is_A_Finite_Number_Above_0(double speed)
    {
        using var config = new ConfigScope();
        Assert.Throws<ArgumentOutOfRangeException>(() => CornflowerConfig.MotionSpeed = speed);
        Assert.Throws<ArgumentOutOfRangeException>(() => CornflowerConfig.PopupSpeed = speed);
        Assert.Throws<ArgumentOutOfRangeException>(() => CornflowerConfig.PageSpeed = speed);
        Assert.Throws<ArgumentOutOfRangeException>(() => CornflowerConfig.TiltSpeed = speed);
        Assert.Throws<ArgumentOutOfRangeException>(() => CornflowerConfig.PivotAndHubSpeed = speed);
        Assert.Throws<ArgumentOutOfRangeException>(() => CornflowerConfig.ControlSpeed = speed);
        Assert.Equal(1, CornflowerConfig.MotionSpeed);
        Assert.Null(CornflowerConfig.PopupSpeed);
    }

    [AvaloniaFact]
    public void A_Motions_Time_Is_The_Real_Time_Times_Its_Speed()
    {
        var real = TimeSpan.FromTicks(1_234_567);
        Assert.Equal(real, CornflowerClock.AtSpeed(real, 1));
        Assert.Equal(TimeSpan.FromTicks(2_469_134), CornflowerClock.AtSpeed(real, 2));
        Assert.Equal(TimeSpan.FromTicks(617_284), CornflowerClock.AtSpeed(real, 0.5));
        // No motion is so long that its time overflows a sum, however fast or slow.
        Assert.Equal(TimeSpan.FromDays(36_500), CornflowerClock.AtSpeed(TimeSpan.FromDays(400), CornflowerConfig.NoMotion));
        Assert.Equal(TimeSpan.FromDays(36_500), CornflowerClock.RealTime(TimeSpan.FromMilliseconds(78), 1e-16));
        Assert.Equal(TimeSpan.FromMilliseconds(39), CornflowerClock.RealTime(TimeSpan.FromMilliseconds(78), 2));
        Assert.Equal(real, CornflowerClock.RealTime(real, 1));

        using var clock = new TestClock();
        clock.At(100);
        Assert.Equal(TimeSpan.FromMilliseconds(180), CornflowerClock.Since(TimeSpan.FromMilliseconds(10), 2));
        var ran = 0.0;
        CornflowerClock.Schedule(() => ran = clock.Now.TotalMilliseconds, TimeSpan.FromMilliseconds(100), 4);
        clock.At(200);
        Assert.Equal(125, ran);
    }
}
