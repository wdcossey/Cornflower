# PopupRoot

Plain theme: Cornflower's design in the era's style, not a reproduction. Nothing in it is measured from the phone.

Status: themed, plain ([ADR 0007](../../decisions/0007-plain-themes.md)), [#234](https://github.com/wdcossey/Cornflower/issues/234) · its look on the Pixel done 2026-11-24 (no timings)

Avalonia's `PopupRoot`, the host of a popup in a window of its own, themed by type in
`src/Cornflower.Themes.Wp81/Controls/PopupRoot.axaml`. The phone had nothing of its own here: Wp81's flyouts, menus and
dialogs draw their own surface. So the host is transparent, with the phone's foreground and font.

## Usage

Nothing to set. A desktop popup that isn't in the overlay layer opens in one; Wp81's own popups and every popup on
Android open in [OverlayPopupHost](../OverlayPopupHost/README.md) instead.

## What it sets

Each brush and size by `DynamicResource`:

| Property | Value |
|---|---|
| `Background` | none (transparent), and `TransparencyLevelHint` Transparent |
| `Foreground` | `PhoneForegroundBrush` |
| `FontFamily` | `PhoneFontFamilyNormal` (Selawik) |
| `FontSize` | `TextStyleLargeFontSize` (18.14, the phone's body text; Simple's 12 until the maintainer's review, 2026-11-30) |
| `FontWeight`, `FontStyle`, `Inline.TextDecorations` | Normal, Normal, none: a popup's text doesn't inherit them from what it opens from |

## The template's parts

A `LayoutTransformControl` (the popup's `Transform`) round `PART_TransparencyFallback` and `PART_VisualLayerManager`
round `PART_ContentPresenter`.

## Known gaps

- **The size is the body text's, 18.14, as the window's is** (12, Simple's, until the maintainer's review of
  2026-11-30 found a popup's text too small on the phone); a popup's own theme sets its text. Wp81's
  Flyout README says its content "inherits the page's text"; it inherits this host's.
- No motion of its own: a popup's motion is its theme's (Wp81's `PhonePopupHost`).
