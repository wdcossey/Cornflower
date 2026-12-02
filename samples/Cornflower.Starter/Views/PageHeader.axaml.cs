using Avalonia;
using Avalonia.Controls;
using Avalonia.Reactive;

namespace Cornflower.Starter.Views;

/// <summary>The title panel at the top of every page but the Pivot, whose own title stands for it.</summary>
public partial class PageHeader : UserControl
{
    public static readonly StyledProperty<string?> TitleProperty =
        AvaloniaProperty.Register<PageHeader, string?>(nameof(Title));

    /// <summary>The 8.1 page title's character spacing, -25 thousandths of an em (<c>PivotHeaderItemCharacterSpacing</c>).</summary>
    private const double TitleSpacing = -25 / 1000.0;

    public PageHeader()
    {
        InitializeComponent();
        AppTitle.Text = App.Title;
        PageTitle.GetObservable(TextBlock.FontSizeProperty)
            .Subscribe(new AnonymousObserver<double>(size => PageTitle.LetterSpacing = TitleSpacing * size));
    }

    /// <summary>The page's title, in lower case as the phone's are.</summary>
    public string? Title
    {
        get => GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == TitleProperty)
            PageTitle.Text = Title;
    }
}
