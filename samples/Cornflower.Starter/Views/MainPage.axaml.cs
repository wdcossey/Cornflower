using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Cornflower.Controls;
using Cornflower.Starter.ViewModels;

namespace Cornflower.Starter.Views;

/// <summary>
/// The Pivot's two lists, and what the view model can't do for itself: put the shown list in its check mode, and
/// take Back to leave it.
/// </summary>
public partial class MainPage : StarterPage
{
    /// <summary>The Pivot's title: the app's name, as an 8.1 Pivot app shows it.</summary>
    public static string PivotTitle => App.Title;

    private MainViewModel? _model;
    private TopLevel? _top;

    public MainPage() => InitializeComponent();

    /// <summary>The list the Pivot shows.</summary>
    internal ListBox ShownList => Pivot.SelectedIndex == 1 ? DoneList : ToDoList;

    protected override void OnDataContextChanged(EventArgs e)
    {
        if (_model is not null)
            _model.PropertyChanged -= OnModelChanged;
        _model = DataContext as MainViewModel;
        if (_model is not null)
            _model.PropertyChanged += OnModelChanged;
        base.OnDataContextChanged(e);
    }

    private void OnModelChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(MainViewModel.IsSelecting))
            ShowCheckMode(_model!.IsSelecting);
    }

    /// <summary>
    /// The 8.1 list's check mode: a tap checks a task rather than opening it. Only the shown list, as the Pivot is
    /// locked meanwhile.
    /// </summary>
    private void ShowCheckMode(bool on)
    {
        var list = ShownList;
        if (!on)
            list.SelectedItems?.Clear();
        ListBoxOptions.SetIsItemClickEnabled(list, !on);
        list.SelectionMode = on ? SelectionMode.Multiple | SelectionMode.Toggle : SelectionMode.Single;
    }

    private void OnItemClick(object? sender, ItemClickEventArgs e)
    {
        if (e.ClickedItem is TaskRow row)
            _model?.Open(row);
    }

    private void OnSelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (_model is not null && sender is ListBox list)
            _model.SelectedCount = list.SelectedItems?.Count ?? 0;
    }

    private async void OnDeleteSelected(object? sender, RoutedEventArgs e)
    {
        if (_model is not null && ShownList.SelectedItems is { } selected)
            await _model.DeleteAsync(selected.OfType<TaskRow>().ToList());
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _top = TopLevel.GetTopLevel(this);
        if (_top is not null)
            _top.BackRequested += OnBackRequested;
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        if (_top is not null)
            _top.BackRequested -= OnBackRequested;
        _top = null;
        base.OnDetachedFromVisualTree(e);
    }

    /// <summary>Back leaves the check mode first, as on the phone, before it leaves the app.</summary>
    private void OnBackRequested(object? sender, RoutedEventArgs e)
    {
        if (e.Handled || _model is not { IsSelecting: true })
            return;
        e.Handled = true;
        _model.StopSelecting();
    }
}
