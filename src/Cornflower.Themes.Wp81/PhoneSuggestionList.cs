using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Platform;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Reactive;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Cornflower.Controls;

namespace Cornflower.Themes.Wp81;

/// <summary>
/// The phone's AutoSuggestBox list on Avalonia's <see cref="AutoCompleteBox"/>, turned on by the AutoCompleteBox theme
/// (<c>Controls/AutoCompleteBox.axaml</c>): where the list hangs, how tall it may be, and what closes it, as #150 read
/// them (tools/refapp/README.md, "AutoSuggestBox", and docs/controls/AutoSuggestBox/PLAN.md).
/// </summary>
/// <remarks>
/// <para><b>Where.</b> The list's top border lies on the box's bottom border: as the list opens, the template's
/// <c>PART_Popup</c> is moved up by the <c>PART_TextBox</c>'s bottom border (2.5), so the list's top is the box's bottom
/// less 2.5 (63.33 on the phone, its box from 26.67 to 65.83). With <c>AutoMaximizeSuggestionArea</c> false and a
/// keyboard that leaves it less than one suggestion's room below, it opens above the box instead, its bottom border on
/// the box's top border (#205: its bottom at 406.25, the box's border from 403.75).</para>
/// <para><b>How tall.</b> As tall as its suggestions, up to the room below the box: down to 2.5 above the keyboard's top
/// while the keyboard is up (twelve suggestions run to 450.83, the keyboard's top 453.33), or above the window's bottom,
/// inside its safe area, when there is none; and never over <see cref="AutoCompleteBox.MaxDropDownHeight"/> (WinRT's
/// <c>MaxSuggestionListHeight</c>). Above the box, up to the safe area's top and no taller than the room a maximized
/// list would have below it (#205: 387.5 for twelve, 151.25 for three). Worked out as it opens, and again while it is
/// open when the keyboard, the window, its safe area or the page's layout changes, the list placed again on the box if
/// the page moved it; for where the page's slide ends (<see cref="PhoneKeyboardPan.StillToGo"/>), not where it is.</para>
/// <para><b>Back and the keyboard.</b> On the phone one Back hides the keyboard, closes the list and takes the focus from
/// the box, in one frame, and the next Back reaches the app (#150). Here the phone popups' Back handler
/// (<see cref="PhonePopupHost.TakeBackFirst"/>, <see cref="PhonePopupDismissal.BackTakesFocusFirst"/>) does it for a
/// box that has the focus, before any popup: it closes the list, clears the focus and marks Back handled, so neither a
/// popup the box is in nor the page's <c>NavigationPage</c> takes it. On Android the keyboard takes the first Back
/// itself and Avalonia never sees it; so the keyboard going down while the box has the focus does the same.</para>
/// <para><b>A tap on a suggestion</b> closes the list and leaves the focus in the box, so the keyboard stays, as on the
/// phone: the template's list and its items take no focus, and the list is closed here as the release selects.</para>
/// <para>The page moves up to put the box at the window's top while the keyboard is up, as the phone's does, or with
/// <c>AutoMaximizeSuggestionArea</c> false only until the box's bottom is at the keyboard's top, 10.42 more while the
/// list is open (<see cref="PhoneKeyboardPan"/>, the TextBox part's); the list is hung and sized again as it moves.</para>
/// </remarks>
internal static class PhoneSuggestionList
{
    /// <summary>Set by the AutoCompleteBox theme.</summary>
    public static readonly AttachedProperty<bool> IsEnabledProperty =
        AvaloniaProperty.RegisterAttached<AutoCompleteBox, bool>("IsEnabled", typeof(PhoneSuggestionList));

    /// <summary>The list's bottom border stops this far above the keyboard's top, or the window's bottom (#150: 450.83 against 453.33).</summary>
    internal const double KeyboardGap = 2.5;

    /// <summary>
    /// The list's least height, one suggestion's (#150: 53.75). A keyboard that leaves less is passed over; with less
    /// room than this at all, the list closes rather than stay open as a sliver.
    /// </summary>
    internal const double OneSuggestion = 53.75;

    /// <summary>Arithmetic's error: a keyboard that leaves the list one suggestion's room, read back a hair short (#201).</summary>
    private const double Rounding = 1e-6;

    /// <summary>
    /// The platform's keyboard of a top level: Avalonia's <see cref="TopLevel.InputPane"/> with its insets manager, or
    /// none. A test replaces it, as no headless top level has one, with a <see cref="PaneKeyboard"/> on a pane of its own.
    /// </summary>
    internal static Func<TopLevel, IPhoneKeyboard?> KeyboardOf = top =>
        top.InputPane is { } pane ? new PaneKeyboard(new AvaloniaPane(pane, top.InsetsManager), top) : null;

    private static readonly AttachedProperty<Hold?> HoldProperty =
        AvaloniaProperty.RegisterAttached<AutoCompleteBox, Hold?>("Hold", typeof(PhoneSuggestionList));

    static PhoneSuggestionList()
    {
        AutoCompleteBox.MaxDropDownHeightProperty.Changed.AddClassHandler<AutoCompleteBox>((box, _) => box.GetValue(HoldProperty)?.Replace());
        IsEnabledProperty.Changed.AddClassHandler<AutoCompleteBox>((box, change) =>
        {
            box.GetValue(HoldProperty)?.Dispose();
            box.ClearValue(HoldProperty);
            if (change.GetNewValue<bool>())
                box.SetValue(HoldProperty, new Hold(box));
        });
        PhonePopupHost.TakeBackFirst(TakesBack);
    }

    public static bool GetIsEnabled(AutoCompleteBox box) => box.GetValue(IsEnabledProperty);

    public static void SetIsEnabled(AutoCompleteBox box, bool value) => box.SetValue(IsEnabledProperty, value);

    /// <summary>
    /// Back while a box of ours has the focus, in the topmost popup if one is open: close its list and take its focus;
    /// Back is taken. A box under an open popup leaves Back to the popup.
    /// </summary>
    private static bool TakesBack(TopLevel top, PhonePopupHost? over)
    {
        if (BoxWithFocus(top) is not { } box || (over is not null && !over.Holds(box)))
            return false;
        LetGo(box);
        return true;
    }

    /// <summary>The box of ours that has the focus in the top level, if one has.</summary>
    internal static AutoCompleteBox? BoxWithFocus(TopLevel top) =>
        (top.FocusManager?.GetFocusedElement() as Visual)?.GetSelfAndVisualAncestors()
            .OfType<AutoCompleteBox>().FirstOrDefault(GetIsEnabled);

    /// <summary>
    /// What the phone does on Back or when its keyboard goes: the box loses the focus, and so its list closes (Avalonia's
    /// box closes it as it loses the focus).
    /// </summary>
    private static void LetGo(AutoCompleteBox box)
    {
        TopLevel.GetTopLevel(box)?.FocusManager?.Focus(null);
    }

    /// <summary>One box's hold on its template's parts, its window and the keyboard.</summary>
    private sealed class Hold : IDisposable
    {
        private readonly AutoCompleteBox _box;
        private Popup? _popup;
        private TextBox? _textBox;
        private Control? _list;
        private Point? _placedAt;

        /// <summary>The next frame's placing, while a tilt round the box draws it away from its place at rest.</summary>
        private IDisposable? _tiltFrame;
        private TopLevel? _top;
        private IPhoneKeyboard? _keyboard;
        private bool _keyboardWasOpen;
        private IDisposable? _clientSize;

        public Hold(AutoCompleteBox box)
        {
            _box = box;
            box.TemplateApplied += OnTemplateApplied;
            box.AttachedToVisualTree += OnAttached;
            box.DetachedFromVisualTree += OnDetached;
            if (TopLevel.GetTopLevel(box) is not null)
                Attach();
            // Turned on after the template was applied (a theme swapped in): its parts as they are.
            var parts = box.GetVisualDescendants().OfType<Control>().Where(c => c.TemplatedParent == box).ToList();
            if (parts.Count > 0)
                Take(parts.OfType<Popup>().FirstOrDefault(p => p.Name == "PART_Popup"),
                    parts.OfType<TextBox>().FirstOrDefault(t => t.Name == "PART_TextBox"));
        }

        /// <summary>The list's room again, for a new <see cref="AutoCompleteBox.MaxDropDownHeight"/>.</summary>
        public void Replace() => Place();

        public void Dispose()
        {
            _box.TemplateApplied -= OnTemplateApplied;
            _box.AttachedToVisualTree -= OnAttached;
            _box.DetachedFromVisualTree -= OnDetached;
            Detach();
            Take(null, null);
        }

        private void OnTemplateApplied(object? sender, TemplateAppliedEventArgs e) =>
            Take(e.NameScope.Find<Popup>("PART_Popup"), e.NameScope.Find<TextBox>("PART_TextBox"));

        private void Take(Popup? popup, TextBox? textBox)
        {
            if (_popup is not null)
            {
                _popup.Opened -= OnOpened;
                _popup.Closed -= OnClosed;
                // Let go: the template's own place again, not the one set here.
                if (_popup != popup)
                {
                    _popup.ClearValue(Popup.PlacementProperty);
                    _popup.ClearValue(Popup.VerticalOffsetProperty);
                }
            }
            if (_textBox is not null)
                _textBox.LayoutUpdated -= OnLaidOut;
            _list?.RemoveHandler(InputElement.PointerReleasedEvent, OnListReleased);
            _popup = popup;
            _textBox = textBox;
            _list = popup?.Child as Control;
            if (_popup is not null)
            {
                _popup.Opened += OnOpened;
                _popup.Closed += OnClosed;
            }
            _list?.AddHandler(InputElement.PointerReleasedEvent, OnListReleased, RoutingStrategies.Bubble, handledEventsToo: true);
        }

        /// <summary>
        /// A suggestion tapped: the list closes, the box keeping the focus. The template's list and items take no focus,
        /// so Avalonia's own close, when the box loses it, doesn't come; and its commit on release is for a mouse alone.
        /// </summary>
        private void OnListReleased(object? sender, PointerReleasedEventArgs e)
        {
            if (e.InitialPressMouseButton == MouseButton.Left
                && (e.Source as Visual)?.GetSelfAndVisualAncestors().OfType<ListBoxItem>().FirstOrDefault() is { IsSelected: true })
                _box.SetCurrentValue(AutoCompleteBox.IsDropDownOpenProperty, false);
        }

        private void OnAttached(object? sender, VisualTreeAttachmentEventArgs e) => Attach();

        private void OnDetached(object? sender, VisualTreeAttachmentEventArgs e) => Detach();

        private void Attach()
        {
            Detach();
            _top = TopLevel.GetTopLevel(_box);
            if (_top is null)
                return;
            _clientSize = _top.GetObservable(TopLevel.ClientSizeProperty).Subscribe(new AnonymousObserver<Size>(_ => Place()));
            if (_top.InsetsManager is { } insets)
                insets.SafeAreaChanged += OnSafeAreaChanged;
            PhoneKeyboardPan.Moved += OnPanMoved;
            _keyboard = KeyboardOf(_top);
            if (_keyboard is not null)
            {
                _keyboardWasOpen = _keyboard.IsOpen;
                _keyboard.Changed += OnKeyboardChanged;
            }
        }

        private void Detach()
        {
            if (_top is not null)
            {
                if (_top.InsetsManager is { } insets)
                    insets.SafeAreaChanged -= OnSafeAreaChanged;
                PhoneKeyboardPan.Moved -= OnPanMoved;
            }
            if (_keyboard is not null)
            {
                _keyboard.Changed -= OnKeyboardChanged;
                _keyboard.Dispose();
            }
            _clientSize?.Dispose();
            _clientSize = null;
            _top = null;
            _keyboard = null;
        }


        private void OnSafeAreaChanged(object? sender, SafeAreaChangedArgs e) => Place();

        /// <summary>The page moved under the open list (a transform, which lays nothing out): hung and sized again.</summary>
        private void OnPanMoved(TopLevel top)
        {
            if (top == _top)
                Place();
        }

        /// <summary>While the list is open, it follows the box as the page lays it out (a scroll, a resize).</summary>
        private void OnOpened(object? sender, EventArgs e)
        {
            if (_textBox is not null)
                _textBox.LayoutUpdated += OnLaidOut;
            Place();
        }

        private void OnClosed(object? sender, EventArgs e)
        {
            _placedAt = null;
            _tiltFrame?.Dispose();
            _tiltFrame = null;
            if (_textBox is not null)
                _textBox.LayoutUpdated -= OnLaidOut;
        }

        private void OnLaidOut(object? sender, EventArgs e) => Place();

        private void OnKeyboardChanged(object? sender, EventArgs e)
        {
            var open = _keyboard?.IsOpen == true;
            var went = _keyboardWasOpen && !open;
            _keyboardWasOpen = open;
            // The focus taken from the dispatcher, not inside the keyboard's change, which Android raises inside its own
            // insets animation callback: see PhoneKeyboardPan's OnKeyboardChanged (the Pixel, 2026-12-02).
            if (went && _top is not null && BoxWithFocus(_top) == _box)
                Dispatcher.UIThread.Post(() =>
                {
                    if (_keyboard?.IsOpen != true && _top is not null && BoxWithFocus(_top) == _box)
                        LetGo(_box);
                }, DispatcherPriority.Normal);
            else
                Place();
        }

        /// <summary>
        /// Hangs the open list from the box's bottom border and gives it the room below, down to the keyboard. A keyboard
        /// that covers nothing, or leaves less than one suggestion's room, is passed over (the list then runs under it to
        /// the window's bottom: a box in a popup, which the page's move doesn't take up); with less room than that at all, the
        /// list closes rather than stay open and unseen.
        /// </summary>
        private void Place()
        {
            if (_popup is not { IsOpen: true } || _textBox is null || _top is null || _list is not { } list)
                return;
            if (_textBox.TranslatePoint(default, _top) is not { } at || _box.TranslatePoint(default, _top) is not { } control)
                return;
            var border = _textBox.BorderThickness;
            // Sized for where the box will be once the page's slide ends, not where the slide has it now (hung from it
            // as it is, so the list goes with it).
            var boxTop = at.Y - PhoneKeyboardPan.StillToGo(_top, _textBox);
            var boxBottom = boxTop + _textBox.Bounds.Height;
            var area = PhonePopupHost.AreaOf(_top);
            var keyboard = _keyboard is { IsOpen: true } open && open.Occluded.Height > 0 ? open.Occluded : (Rect?)null;
            var top = boxBottom - border.Bottom;
            var keyboardShort = keyboard is { } covered && covered.Top - KeyboardGap - top < OneSuggestion - Rounding;
            // A box not maximized whose keyboard leaves its list less than one suggestion's room below opens it above
            // (#205), covered or not, as tall as its suggestions up to the room a maximized list would have below the
            // box (387.5 for twelve on the phone, from 18.75 to 406.25) and to the safe area's top. Not a box the page's
            // move doesn't take (a ContentDialog's): above it could still be under the keyboard, so it runs down as before.
            var above = keyboardShort && !AutoCompleteBoxOptions.GetAutoMaximizeSuggestionArea(_box) && PhoneKeyboardPan.Moves(_top, _textBox);
            double room;
            // The box's own top, above it: its border's, under the TextBox part's header.
            var borderTop = 0d;
            if (above)
            {
                borderTop = _textBox.GetVisualDescendants().OfType<Border>()
                    .FirstOrDefault(b => b.Name == "BorderElement" && b.TemplatedParent == _textBox)?.TranslatePoint(default, _textBox)?.Y ?? 0;
                var maximized = keyboard!.Value.Top - KeyboardGap - (area.Top + at.Y + _textBox.Bounds.Height - control.Y - border.Bottom);
                room = Math.Min(boxTop + borderTop + border.Top - area.Top, maximized);
            }
            else
            {
                var bottom = area.Bottom;
                if (keyboard is { } under && !keyboardShort)
                    bottom = Math.Min(bottom, under.Top);
                room = bottom - KeyboardGap - top;
            }
            if (room < OneSuggestion - Rounding)
            {
                _box.SetCurrentValue(AutoCompleteBox.IsDropDownOpenProperty, false);
                return;
            }
            // The list's border on the box's: its top on the bottom border below, its bottom on the top border above.
            var placement = above ? PlacementMode.Top : PlacementMode.Bottom;
            var offset = above ? borderTop + border.Top : -border.Bottom;
            // Avalonia places an open popup again only when its target's own bounds change, not when the page moves the
            // target (a scroll, a margin, the pan); an offset change places it again, so the list stays hung from the box.
            if (_placedAt is { } was && (was != at || _popup.Placement != placement))
                _popup.VerticalOffset = offset - 1;
            _popup.Placement = placement;
            _popup.VerticalOffset = offset;
            _placedAt = at;
            list.MaxHeight = Math.Min(room, _box.MaxDropDownHeight);
            // A tilt round the box (a ListView item's, tapped as the list opens) draws it away from its place at rest,
            // and its frames lay nothing out: hung and sized again each frame until the tilt is over, so the list follows
            // the box and ends hung from it at rest, sized for it, as the pan moves the page for it at rest (#302).
            if (PhoneKeyboardPan.InAtRest(_textBox, default, _top) is { } rest
                && (Math.Abs(rest.X - at.X) > 0.01 || Math.Abs(rest.Y - at.Y) > 0.01) && _tiltFrame is null)
                _tiltFrame = CornflowerClock.RequestFrame(_textBox, () =>
                {
                    _tiltFrame = null;
                    Place();
                });
        }
    }

    /// <summary>
    /// The platform keyboard, as the list and the page's pan need it: up or not, what it covers, and when either changes,
    /// whether the platform's pane says so or not.
    /// </summary>
    internal interface IPhoneKeyboard : IDisposable
    {
        bool IsOpen { get; }

        /// <summary>What it covers, in the top level's coordinates.</summary>
        Rect Occluded { get; }

        event EventHandler? Changed;
    }

    /// <summary>
    /// What <see cref="PaneKeyboard"/> reads of the platform: Avalonia's input pane, and when the window's insets change.
    /// An interface of its own, as C# can't implement <see cref="IInputPane"/> or <see cref="IInsetsManager"/> (both
    /// <c>[NotClientImplementable]</c>), and a test's keyboard is one.
    /// </summary>
    internal interface IPlatformPane
    {
        InputPaneState State { get; }

        Rect OccludedRect { get; }

        event EventHandler<InputPaneStateEventArgs>? StateChanged;

        /// <summary>The window's insets have changed (Android's every <c>OnApplyWindowInsets</c>), the keyboard's among them.</summary>
        event EventHandler? InsetsChanged;
    }

    /// <summary>
    /// Avalonia's input pane as an <see cref="IPhoneKeyboard"/>, read again when the pane may have changed without saying
    /// so (#232).
    /// </summary>
    /// <remarks>
    /// <para>Android raises <see cref="IInputPane.StateChanged"/> only as the keyboard's insets start to animate
    /// (<c>AndroidInsetsManager.OnStart</c>, Avalonia 12.1.4, API 31 and later), with where it ends; its
    /// <see cref="IInputPane.OccludedRect"/> is worked out from the window's insets and client size whenever it is read. A
    /// rotation with the keyboard up, or Gboard growing (its emoji panel, its suggestions strip), changes the insets with
    /// no new state change: Avalonia raises the insets manager's <see cref="IInsetsManager.SafeAreaChanged"/> (from every
    /// <c>OnApplyWindowInsets</c>), and the window's <see cref="TopLevel.ClientSize"/> changes on a rotation, maybe after
    /// the insets. On either, the pane is read again, once, after whatever else is being raised with it: Avalonia raises
    /// <c>SafeAreaChanged</c> before it sets the pane's new <see cref="IInputPane.State"/> in the same call. The read is
    /// at <see cref="DispatcherPriority.Normal"/>, ahead of the next frame; if the keyboard is found up, or up and
    /// covering another rect, than was last told, <see cref="Changed"/> is raised (a keyboard found down is told only if
    /// it stays down, below), so the list is hung and the page panned for the keyboard
    /// as it is. A new client size has already been laid out by then (<c>TopLevel.HandleResized</c> runs a layout pass
    /// as it sets it), so the boxes are read where the new size puts them.</para>
    /// <para>The same read places the list right when the insets come before the pane's change (#232's second point):
    /// the list, placed as the insets changed, read the pane's old state then; the read finds the new one, ahead of the
    /// frame, and the list is placed again.</para>
    /// <para><b>Down with no word from the pane.</b> A read that finds the keyboard down while it was last told up is
    /// not told at once: Android takes the keyboard down for a moment across a rotation (the Pixel, 2026-12-02: the
    /// pane closed about 130 ms, then up again, with no state change either way), and the focus would go with it. It
    /// is read again <see cref="DownAfter"/> later, on <see cref="CornflowerClock"/>, and told then if the keyboard is
    /// still down: an app sent to the background with the keyboard up comes back with it down and no state change at
    /// all (#232's third point: the page stayed moved and the box kept the focus). A keyboard found up again after such
    /// a read is told even where it covers what it did before, as the moment it was down has been read by others
    /// (the page's pan, laid out anew for a rotation in that moment, put the page down).</para>
    /// </remarks>
    internal sealed class PaneKeyboard : IPhoneKeyboard
    {
        /// <summary>
        /// How long a keyboard read down with no word from the pane must stay down to be told down: far past a
        /// rotation's moment down (about 130 ms on the Pixel 8, 2026-12-02), as one told down takes the box's focus.
        /// </summary>
        internal static readonly TimeSpan DownAfter = TimeSpan.FromSeconds(1);

        private readonly IPlatformPane _pane;
        private readonly IDisposable _clientSize;
        private Rect _end;
        private (bool Open, Rect Occluded) _told;
        private bool _readPosted;
        private bool _disposed;

        /// <summary>A read has found the keyboard down since it was last told up; the next read up tells it.</summary>
        private bool _readDown;

        /// <summary>The read again, <see cref="DownAfter"/> after a read found the keyboard down.</summary>
        private IDisposable? _downCheck;

        /// <summary>The window's client size has changed since the last read.</summary>
        private bool _sizeChanged;

        /// <summary>The pane has had a rect of its own since its last change: an empty one is then what it covers.</summary>
        private bool _paneHasOne;

        public PaneKeyboard(IPlatformPane pane, TopLevel top)
        {
            _pane = pane;
            _pane.StateChanged += OnStateChanged;
            _pane.InsetsChanged += OnInsetsChanged;
            _clientSize = top.GetPropertyChangedObservable(TopLevel.ClientSizeProperty)
                .Subscribe(new AnonymousObserver<AvaloniaPropertyChangedEventArgs>(_ =>
                {
                    _sizeChanged = true;
                    ReadSoon();
                }));
            _told = Now;
        }

        public bool IsOpen => _pane.State == InputPaneState.Open;

        /// <summary>
        /// Where an opening keyboard ends, as Avalonia reports the change when the pane's animation starts and Android's
        /// <see cref="IInputPane.OccludedRect"/> can still be empty then (Avonic's <c>KeyboardAssist</c>); else the pane's.
        /// </summary>
        public Rect Occluded => IsOpen && _end.Height > 0 ? _end : _pane.OccludedRect;

        public event EventHandler? Changed;

        /// <summary>What a reader is told: up or not, and what it covers while it is.</summary>
        private (bool, Rect) Now => IsOpen ? (true, Occluded) : (false, default);

        public void Dispose()
        {
            _disposed = true;
            StopDownCheck();
            _pane.StateChanged -= OnStateChanged;
            _pane.InsetsChanged -= OnInsetsChanged;
            _clientSize.Dispose();
        }

        private void OnStateChanged(object? sender, InputPaneStateEventArgs e)
        {
            _end = e.NewState == InputPaneState.Open ? e.EndRect : default;
            _paneHasOne = false;
            StopDownCheck();
            _told = Now;
            Changed?.Invoke(this, EventArgs.Empty);
        }

        private void OnInsetsChanged(object? sender, EventArgs e) => ReadSoon();

        private void ReadSoon()
        {
            if (_readPosted)
                return;
            _readPosted = true;
            Dispatcher.UIThread.Post(Read, DispatcherPriority.Normal);
        }

        /// <summary>
        /// The pane as it is now, told if it differs from what was last told. Up, its own rect stands for the end rect
        /// (a rotation's or a grown keyboard's makes that stale) once it has had one, an empty one then included (a
        /// keyboard turned floating covers nothing); before that, an empty one is the pane not caught up with its own
        /// change yet, and the end rect stands. Down is not told at once, as Android can report the keyboard hidden for
        /// a moment in a rotation's insets: it is read again <see cref="DownAfter"/> later (<see cref="ReadDownAgain"/>),
        /// counted afresh from a new client size that comes while it is down, so a slow rotation has the whole of it
        /// from its own size.
        /// </summary>
        private void Read()
        {
            _readPosted = false;
            var sizeChanged = _sizeChanged;
            _sizeChanged = false;
            if (_disposed)
                return;
            if (!IsOpen)
            {
                _paneHasOne = false;
                if (_told.Open)
                {
                    _readDown = true;
                    if (sizeChanged)
                    {
                        _downCheck?.Dispose();
                        _downCheck = null;
                    }
                    _downCheck ??= CornflowerClock.Schedule(ReadDownAgain, DownAfter);
                }
                return;
            }
            var covered = _pane.OccludedRect;
            if (covered.Height > 0 || _paneHasOne)
            {
                _end = covered;
                _paneHasOne = true;
            }
            var wasDown = _readDown;
            StopDownCheck();
            var now = Now;
            if (now == _told && !wasDown)
                return;
            _told = now;
            Changed?.Invoke(this, EventArgs.Empty);
        }

        /// <summary>The keyboard read down, still down <see cref="DownAfter"/> later with no word from the pane: told down.</summary>
        private void ReadDownAgain()
        {
            _downCheck = null;
            if (_disposed || IsOpen || !_told.Open)
                return;
            _readDown = false;
            _told = Now;
            Changed?.Invoke(this, EventArgs.Empty);
        }

        private void StopDownCheck()
        {
            _downCheck?.Dispose();
            _downCheck = null;
            _readDown = false;
        }
    }

    /// <summary>Avalonia's input pane and the window's insets manager, as an <see cref="IPlatformPane"/>.</summary>
    private sealed class AvaloniaPane(IInputPane pane, IInsetsManager? insets) : IPlatformPane
    {
        private EventHandler? _insetsChanged;

        public InputPaneState State => pane.State;

        public Rect OccludedRect => pane.OccludedRect;

        public event EventHandler<InputPaneStateEventArgs>? StateChanged
        {
            add => pane.StateChanged += value;
            remove => pane.StateChanged -= value;
        }

        public event EventHandler? InsetsChanged
        {
            add
            {
                if (_insetsChanged is null && insets is not null)
                    insets.SafeAreaChanged += OnSafeAreaChanged;
                _insetsChanged += value;
            }
            remove
            {
                _insetsChanged -= value;
                if (_insetsChanged is null && insets is not null)
                    insets.SafeAreaChanged -= OnSafeAreaChanged;
            }
        }

        private void OnSafeAreaChanged(object? sender, SafeAreaChangedArgs e) => _insetsChanged?.Invoke(this, EventArgs.Empty);
    }
}
