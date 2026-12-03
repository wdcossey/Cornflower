# The keyboard's pan (#179)

While the keyboard is up, the page moves up so the focused text box is not under it, and comes back down when the
keyboard goes. For every box with Wp81's TextBox or PasswordBox theme, the AutoSuggestBox's TextBox part included. A
TextBox that keeps Simple's theme inside a Simple template (`HoleParts`: NumericUpDown, CalendarDatePicker) doesn't
move the page (a known gap). It is the
phone shell's, not a control's, so it is a shared behaviour (rung 2): `PhoneKeyboardPan`, internal to the theme,
turned on by the TextBox and PasswordBox themes' own setter (the AutoSuggestBox's TextBox part has the TextBox theme).

Status: done · tests and breakage pass · device run passed 2026-11-18 (Pixel 8, Release: at 11:51 on `a0f1a02` it
found two faults, fixed in `07a0d02`; again at 12:02 on `07a0d02`, every step of #196's list passed on the textbox,
passwordbox and autosuggestbox pages) · no real-window run (a desktop shows no keyboard pane) · [#201](https://github.com/wdcossey/Cornflower/issues/201)
(the caret rule, `AutoMaximizeSuggestionArea`): tests and breakage pass, device run passed 2026-11-18 (Pixel 8, Release,
on `6bce3d4`, 13:24: a covered TextBox and the PasswordBox stop with the caret's bottom on the keyboard's top, the
PasswordBox's Show Password row under the keyboard; the default AutoSuggestBox at the window's top; the one with
`AutoMaximizeSuggestionArea` false moved only until one suggestion fits; the status bar clean) · [#206](https://github.com/wdcossey/Cornflower/issues/206)
(the slide, and a covered AutoSuggestBox with `AutoMaximizeSuggestionArea` false, as #205 read them): tests and
breakage pass, device run passed 2026-11-18 (Pixel 8, Release, over wireless adb, on `ddb3772`, 16:37 to 16:52: the "not maximized" box
moved until its bottom met the keyboard's top, with "a" typed its list opened above it and the page went a little
further; the default box and the last TextBox slid, a frame part way each time: a slide, not its curve) ·
[#197](https://github.com/wdcossey/Cornflower/issues/197) (Back takes the focus): tests and breakage pass, device run passed 2026-11-18 (Pixel 8, Release,
on `840c2d9`, 15:17 to 15:21: the first Back hid the keyboard and left the box at rest on the textbox, passwordbox and
autosuggestbox pages and in a ContentDialog, which stayed; the second went on).

## What the phone does (read)

From #150 (`tools/refapp/README.md`, "Tier 3's popups: their layout, the pickers' bar and the keyboard"):

- Focusing the AutoSuggestBox brought the keyboard up in the same frame, and moved the page up until the control's
  top (its header's) was at the window's top: the box, 48.33 to 87.5 at rest, went to 26.67 to 65.83, 21.67 up. The
  keyboard covered none of it.
- The keyboard is 346.67 tall from y 453.33.
- In a ContentDialog a focused TextBox's dialog stayed at the top, the keyboard below.
- The keyboard takes Back first: one Back hides it and takes the focus from the box; in a ContentDialog the dialog
  stays, and the second Back closes it.

From #200 (`tools/refapp/README.md`, "The keyboard's pan"; `ref/wp81/KeyboardPan/`), boxes 300 and 560 down:

- **The AutoSuggestBox goes to the top because of `AutoMaximizeSuggestionArea`** (true by default): 312.08 up from 300
  down, the keyboard nowhere near it. With it false the page doesn't move for that box.
- **A TextBox or PasswordBox the keyboard doesn't cover doesn't move.**
- **One it covers moves the least that shows its caret**, not the whole box: 176.25 (TextBox) and 116.25 (PasswordBox)
  up from 560 down, the caret's bottom at 452.92 against the keyboard's 453.33 and 512.92 against 513.75; 8.33 and 7.92
  of the box stay under the keyboard. The PasswordBox's keyboard has no suggestion strip: 60.42 lower.
- **In a ScrollViewer** the box ends where it does on the page.

From #205 (`tools/refapp/README.md`, "The keyboard's pan: an AutoSuggestBox without the maximized list, ..."):

- **A covered AutoSuggestBox with `AutoMaximizeSuggestionArea` false moves its whole box** above the keyboard: 184.58
  for the control 572.08 to 637.92 down, its bottom border at the keyboard's top. With suggestions its list opens
  **above** the box (its bottom 406.25, on the box's top border; 151.25 tall for three, 387.5 for twelve, from 18.75),
  and the page goes **10.42** further, 195 in all.
- **The reveal row doesn't change the move**, and **a ScrollViewer doesn't scroll**: its `VerticalOffset` stays 0.
- **It slides, both ways**, in a recording of about 30 frames a second: up in about 0.3 s, slowing as it goes, from
  the keyboard's start (the first moved frame 35 to 70 ms after it, already 0.23 of the way); down in about 0.2 s,
  slow first and fast last.

## What is assumed (not read)

- **A box in a tilting container is measured as at rest** (#302). A tap on a box inside a ListView item, a Button's
  content or any control with `Tilt.IsEnabled` tilts that container, and the keyboard comes up while the tilt holds
  and eases back (182.6 ms and 167 ms). The page moves for where the box will be once the tilt is over, as the rule is
  read for a box at rest; the phone's pan for a tilted box is unread. Measured through the tilt, the box sank under the
  keyboard by the tilt's sink as it ended (6 to 10 in #297's DataGrid).
- **The caret is its line.** The phone's caret is 27.08 tall from 3.33 inside the border; here the caret's line (the
  text presenter's, 1.33 em), from where the presenter's layout puts it, ends 30.28 inside the border against the
  phone's 30.41. The page stops with that line's bottom at the keyboard's top, no gap: the phone stopped 0.41 and 0.83
  short (one and two raw pixels), so within a view pixel. For a box of many lines, the caret's line.
- **The box's top stays in the window.** A box taller than the room above the keyboard goes up no further than puts
  its top (its header's) at the safe area's top, as before.
- **The 10.42 is the list's.** #205 gave the text and the list together, so it can't say which moves the page the
  further 10.42; it is applied as the list opens (`PhoneKeyboardPan.ListAboveLift`), and kept when it closes (the
  least change, as for the focus). The list opens above whenever the keyboard leaves it less than one suggestion's
  room below, covered or not: a box just above the keyboard no longer lifts the page for its list, as #201 did (the
  phone's uncovered box is unread). One with room below opens it below. A box the page's move doesn't take (a
  ContentDialog's) keeps the old rule, the list running down past the keyboard, as above it could still be under it.
- **A slide aimed again the same way** (the list opening as the page rises, the keyboard reporting again) goes on from
  where the page is and ends when it would have, rather than start a whole slide again.
- **The list above is as tall as a maximized list could be**: no taller than the room from a box at the window's top
  down to the keyboard (387.5, which the phone's twelve showed as its `MaxHeight`), and no higher than the safe area's
  top.
- **The slide's curves.** WinRT's exponential ease (`PhoneEase`, as every fitted motion here): up, ease-out exponent
  2 over 300 ms; down, ease-in 3.5 over 200 ms, fitted to the recording's frames, which are too far apart for more.
  It starts as the keyboard's change is reported, as the fit puts the phone's start with the keyboard's (the first
  moved frame ~32 ms in), so no delay is added. A change midway slides from where the page is.
- **A box in a ScrollViewer moves with the page**, as #205 read: the ScrollViewer is not scrolled. One exception, not
  read on the phone (#232): a caret's line the ScrollViewer cuts off, which no move of the page can show, is first
  scrolled back into its view after a rotation, the least scroll (see "How it works").
- **Landscape** is the same rule with the keyboard Avalonia reports.

## How it works

- Avalonia shows the keyboard on focus and says what it covers (`TopLevel.InputPane`: `State`, `OccludedRect`,
  `StateChanged`). Android neither pans nor resizes the Avalonia view (the sample's activity sets no
  `windowSoftInputMode`). The keyboard is read through `PhoneSuggestionList.KeyboardOf`, the seam the AutoSuggestBox's
  list already uses, which a test replaces with a fake.
- One pan per window, made the first time a box of ours in it takes the focus. It works out the move afresh as the
  keyboard comes up, changes or goes (so a keyboard that grows shorter brings the page down with it). As the focus
  comes to or leaves a box (once the focus has settled) it changes the move the least, so a box already in view
  leaves the page where it is. The box the page moved for leaving the window brings the page back.
- **A change the pane doesn't report** (#232). Android raises `StateChanged` only as the keyboard's insets start to
  animate (Avalonia 12.1.4's `AndroidInsetsManager.OnStart`), and works `OccludedRect` out from the window's insets
  and client size whenever it is read. A rotation with the keyboard up, or Gboard growing (its emoji panel, its
  suggestions strip), changes the insets with no new state change: Avalonia raises the insets manager's
  `SafeAreaChanged`, and on a rotation `ClientSize` changes, maybe after the insets. On either, `PaneKeyboard` reads
  the pane again, once, at `DispatcherPriority.Normal` (ahead of the next frame, and after Avalonia has set the pane's
  state, which it sets just after raising `SafeAreaChanged`; a new client size is laid out by then, as
  `TopLevel.HandleResized` runs a layout pass); if the keyboard is found up, or up over another rect (an empty one
  included, once the pane has had a rect of its own: a keyboard turned floating), it reports a change, so the page is
  panned afresh for the boxes where the window now lays them out, and the list hung again. A re-read **slides** as any
  other change of the keyboard does (`KeyboardPanSlide`), from where the page is: Android animates the keyboard's own
  change of height, and a rotation lays the whole window out anew, so a jump would be the one motion here that doesn't
  follow the keyboard. A keyboard the read finds down is not reported at once, as Android takes it down for a moment
  across a rotation (the Pixel, 2026-12-02: about 130 ms, no state change either way). It is read again
  `PaneKeyboard.DownAfter` (1 s) later, on `CornflowerClock` (counted afresh from a new client size that comes while
  it is down, so a slow rotation has the whole second from its own size), and reported then if it is still down, so the focus
  goes and the page comes back: an app sent Home with the keyboard up comes back with it down and no state change at
  all (#232's third point; the page stayed moved and the box kept the focus). A keyboard found up again after such a
  read is reported even over the rect it covered before, as the moment it was down has been read by the pan. The same read places the
  list again when the insets come before the pane's change: the list placed as the insets changed read the old state,
  and the read, ahead of the frame, finds the new one. A list that placement closed for want of room (a rotation read
  against the old keyboard) stays closed: that was so before, and is unchecked on a device.
- **A rotation lays the page out anew** (#232, after the Pixel's check of the above). The pan also works the move
  out afresh on the window's own `ClientSize` change, once, posted at `DispatcherPriority.Normal`. The new size is
  laid out by then because `TopLevel.HandleResized` runs a layout pass as it sets it (the post itself runs ahead of
  the render pass's layout). A rotation whose insets have already told the keyboard's new rect changes nothing the
  keyboard tells, and the page would stay moved for the box where the old size had it.
- **A box its ScrollViewer cuts off** (#232). The Pixel's `textbox` page, its `message` box focused and the phone
  turned with the keyboard up: the page went up its 290 for the caret, worked out right from the landscape layout and
  the landscape keyboard, and the box stayed out of sight, as the landscape view is shorter and left the box below
  the page's ScrollViewer's view. The move takes the ScrollViewer with it, so it can't show what the ScrollViewer cuts
  off. So on a new client size, with the keyboard up, before the move is worked out, every ScrollViewer round the box
  that cuts the caret's line off below (an AutoSuggestBox's, its box) scrolls down the least that brings the line's
  bottom to its view's foot, from the innermost out, each laid out before the next is read. Only then: a keyboard's
  or the focus's change scrolls nothing, so a page the user scrolled stays where they put it, and a line in view
  scrolls nothing, so #200's and #205's reads (a box in view moves with the page, the scroll stays) hold. The offsets
  are set by the pan, not through Avalonia's `BringIntoView`, which the first ScrollViewer that scrolls takes (an
  outer one would stay) and which a Hub turns into a move to the box's section. The Pixel's diagnostic run
  (2026-12-02) showed why that wasn't enough on the phone: Android takes the keyboard down for a moment across the
  rotation, the new size comes in that moment, and the pan, finding no keyboard, scrolled nothing; the keyboard back,
  it moved the page 288.66 for the caret, and the box stayed below the view (caret 458.57 in it, the view 383.24). So
  a new size that finds the keyboard down while it was last told up leaves the scroll owed to the focused box, and it
  is done as the keyboard comes back, if that box still has the focus.
- **The slide** runs on `CornflowerClock`'s frames, so tests step it. `CornflowerConfig.KeyboardPanSlide` (300 ms)
  is the time up, two thirds of it down; 0 or less, or `CornflowerConfig.Animated` off, and the page jumps. It is a
  time of its own: `MotionSpeed` and the areas' speeds don't scale it. Where the page goes (`ShiftOf`) is worked out
  from where the box would be unmoved (the transform as it is now, mid-slide), and the AutoSuggestBox's list is sized
  for where the slide ends (`StillToGo`), so a list that opens as the page starts to rise doesn't find no room and
  close.
- The move is a `TranslateTransform` at animation priority on the window's presenter of its content, not on the
  content: the content's own transform (an app's, a page's motion) is left alone, and a new content is moved as the
  old was. Hit testing follows it: a tap on the moved box reaches it.
- The moved content is cut at the safe area's top, so it goes under Android's status bar unseen, as the phone's page
  slides under its system tray, which stays (the Pixel run of a0f1a02 showed text over the clock without it). What the
  move leaves bare, under the status bar and below the page's end, shows the page's background
  (`ApplicationPageBackgroundThemeBrush`, on the window at animation priority), not the window's own: the Pixel showed
  Simple's grey in a band between the page's end and the keyboard when the AutoSuggestBox moved the page further than
  the keyboard is tall.
- The popups (the phone's are in the overlay layer), the safe area and the keyboard stay where they are. A box in a
  popup, a ContentDialog's included, moves nothing. A box in a popup that is a window of its own (a desktop's) moves
  nothing either.
- The AutoSuggestBox's list is hung from the box and sized to the keyboard again as the page moves
  (`PhoneKeyboardPan.Moved`, which `PhoneSuggestionList` listens to): a transform lays nothing out, so nothing else
  would tell it.
- **Back and the keyboard** (#197). On Android the keyboard takes the Back that hides it, and Avalonia never sees it:
  on the Pixel (#196's run) that Back left the page where it was and the box focused, where a Back reaching the app
  would have gone back a page. So the keyboard going down (the pane open, then not) while a box of ours has the focus
  clears the focus (not a read-only box's: it has no keyboard, so the keyboard going as the focus comes to it is the
  last box's), the AutoSuggestBox's TextBox part included, as `PhoneSuggestionList` already did for it. A
  Back Avalonia does see while a box has the focus (a hardware keyboard, a desktop) clears it too, through
  `PhonePopupHost.TakeBackFirst`, before any popup, and is taken; the next Back goes on. Android's own hide key (none
  on the phone) does the same; so does the keyboard going as the app leaves the screen, the box unfocused on return.
- **Measured through every transform but the tilt's.** The box's place, its caret line's and its bottom are taken to
  the window, or to a ScrollViewer's presenter, through each ancestor's offset and `RenderTransform` as `TranslatePoint`
  takes them, the page's own move and a Pivot's or Hub's included, but a tilt shown on the way is left out and its
  target's own transform taken instead (`Tilt.ToAncestorUntilted`, the walk the tilt's eye already made). The
  AutoSuggestBox's list is placed where the box is drawn, so while a tilt round the box draws it away from its place at
  rest, the list is placed again each frame, ending hung from the box at rest.
- **Avalonia's caret handle goes with the box.** Avalonia draws a box's caret and selection handles in the window's
  overlay, which the pan doesn't move, and places them again only after a layout pass, from the box's effective
  viewport, which takes the pan's transform in. The pan changes only its transform, which starts no pass, so each move
  (each frame of the slide, and the page given back) asks for one, the moved content's own arrange; a frame's
  callbacks run ahead of its layout, so the handle moves in the same frame. Without it the handle stayed where the box
  was (seen in #302's frames, 2026-12-02).
- **On the raw pixel grid** (#315). Where the page stops is rounded up to the next raw pixel, so the caret's line ends
  at the keyboard's top or less than a raw pixel above it (the phone's ended one raw pixel above, #200: 452.92 against
  453.33), and each frame of the slide is put on the nearest raw pixel. The page is laid out on the grid; moved off it,
  a box's border and its fill met inside a pixel and their smoothed edges left a darker row there, at the top and the
  bottom of each box the page moved (the Pixel, 2026-12-03). `ListAboveLift` is #205's 25 raw pixels, written as
  25 / 2.4, so the list's further move stays on the grid.

## From Avonic

Avonic (Ionic for Avalonia) solved the same problem for Ionic's inputs (`InputShims`, `KeyboardAssist`). Taken:

- **Avalonia's keyboard facts.** It reports the pane's change as its animation starts, and Android's `OccludedRect` can
  still be empty then: the keyboard here reads the change's `EndRect` while the pane is open
  (`PhoneSuggestionList`'s `PaneKeyboard`, so the list gains it too).
- **Windows.** Every window has a pane, the touch keyboard, whose place can be beside or below the window: only what
  it covers of the window counts, and a pane over none of it moves nothing. macOS and Linux have no pane, so nothing
  moves on a desktop with no touch keyboard.
- **Focus moving between boxes keeps the move.** Avonic waits 120 ms after focus leaves; here the pan waits for the
  focus to settle (the dispatcher's next turn), as the move is worked out again from the next box at once.

Not taken: Ionic's mechanics and numbers. Ionic pads the scroll content at its end by the keyboard's height and
scrolls the field to 50 above the keyboard over 150 to 400 ms. The phone's shell moves the page instead, and its
numbers are #150's and #200's, its motion #205's.

## Tests

`tests/Cornflower.Tests/Behaviours/KeyboardPanTests.cs`, with a fake keyboard at #150's place:

- A TextBox under the keyboard goes up until its caret's line ends at the keyboard's top, its bottom left under it; a hit test at its new place reaches
  it; the keyboard going down brings it back.
- The PasswordBox theme does the same.
- A TextBox above the keyboard stays.
- The keyboard changing its height moves the page afresh.
- The box leaving the window brings the page back.
- The content's own transform is left alone.
- The moved page is cut at the safe area's top; what the move leaves bare shows the page's background.
- The focus moving to another box moves the page the least; off every box, the page comes back.
- A box at the end of a ScrollViewer moves with the page; the scroll stays.
- A rotation with the keyboard up that leaves the box below its ScrollViewer's view scrolls the least that brings the
  caret's line into it, and the page moves for the rest, the line at the landscape keyboard's top: the insets first,
  or the size first (#232). The caret's line of a box taller than the view, not the box's top, is brought in; each
  ScrollViewer that cuts the line off scrolls, an outer one too; a keyboard's change leaves a page the user scrolled.
  The size coming in the keyboard's moment down (Android's), the line is brought into view as the keyboard comes
  back; the keyboard back over the rect it covered before moves the page again.
- The insets alone showing the keyboard down take nothing for a moment, nor after it if the keyboard comes back in
  it; still down `PaneKeyboard.DownAfter` later (Home and back), the focus goes and the page comes back (#232). A new
  size while it is down counts the second afresh; a window closed meanwhile leaves nothing pending.
- A box in an overlay popup moves nothing. (A popup that is a window of its own the headless platform never makes,
  so that guard has no test.)
- A keyboard over none of the window (Windows' touch keyboard beside it) moves nothing.
- Under Simple alone nothing moves.
- The keyboard going down takes the focus from a TextBox or PasswordBox, not inside the pane's change (the Pixel,
  2026-12-02: Android raises it inside its insets animation callback, and the keyboard hidden there cancels the
  animation its keyboard Back drives, which throws and kills the app), and the next Back is the page's; a keyboard
  that changes while up takes nothing, nor does its going with the focus elsewhere, on a read-only box (which has no
  keyboard) or on a box not ours. A Back with a box focused takes the focus and is taken; one under an open popup
  leaves Back to the popup. In a ContentDialog either takes the focus, the dialog staying, and the next Back closes
  it. A keyboard already up when a box first takes the focus still takes it as it goes. Under Simple alone neither
  takes it.
- The AutoSuggestBox goes up until its top is at the window's top, and its list then hangs from the box and runs down
  to 2.5 above the keyboard (#150's 63.33 and 450.83).
- #200's boxes 560 down move as the phone's did: 176.25 and 116.25 within a view pixel, the caret's line at the
  keyboard's top (TextBox and PasswordBox, each with its keyboard).
- A box whose bottom the keyboard covers but not its caret stays.
- In a box of many lines the caret's line, not the last, ends at the keyboard's top.
- `AutoMaximizeSuggestionArea` false: an AutoSuggestBox the keyboard doesn't cover stays; #205's covered one goes
  184.58, its bottom to the keyboard's top, then with three or twelve suggestions 195, the list above the box (its
  bottom 406.25, 151.25 and 387.5 tall).
- The slide: up on the ease-out over 300 ms and down on the ease-in over 200, the box where each frame has it, the page
  given back at rest; the config's time read (150 ms), 0 or less or `Animated` off jumping; a keyboard changing midway
  aims from where the box rests; a slide turned midway goes from where the page is; the list opened as the page starts
  to rise is sized for where it ends.
- A box in a ListView item, tapped and the keyboard up 100 ms later while the item is tilted, stops with its caret
  line at the keyboard's top once the tilt is over (#302). (`AutoSuggestBoxTests`: an AutoSuggestBox in a tilting
  slot, its list opened mid-tilt, follows the box and ends hung from it at rest down to the keyboard.)
- The caret handle of a box tapped by touch goes with the box at each frame of the slide up and of the slide down
  (a keyboard grown shorter, the box still focused), at its caret line's bottom at rest, and back at its place once
  the page is given back.
- The page moved stops on the raw pixel grid, and a box it moves is drawn with its fill one colour from its border's
  inside edge to the other, with no seam (#315); the slide's frames are each on the nearest raw pixel.

`tests/Cornflower.Tests/Sample/TextBoxPageTests.cs`: the TextBox page's last box, scrolled to and tapped, moves up over
the keyboard and back; and the Pixel's steps for #232: the `message` box focused, the keyboard up, the window turned,
and the caret's line in the page's view at the landscape keyboard's top.

## Left out, with reasons

- **Moving again while the box grows or the caret moves** (a many-line box gaining a line, or the caret going down a
  line, with the keyboard up), or as the page is laid out anew for any reason but a new client size. The move is
  worked out on the keyboard's, the focus's and the client size's changes only, a change the pane doesn't report (a
  rotation, a keyboard that grows: #232) counted as the keyboard's.
- **Scrolling a ScrollViewer instead.** See above. A ScrollViewer scrolls only for a part it cuts off (#232). If a
  read shows the phone scrolls for a box in view too, the pan would scroll the nearest ScrollViewer first and move the
  page only for what is left.
