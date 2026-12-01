using System.Collections.Generic;
using System.Linq;
using Avalonia.Collections;
using Avalonia.Controls;

namespace Cornflower.Sample.Pages;

/// <summary>A row of the plain data grid page: a song's title (editable), artist, length, and whether it is liked.</summary>
public sealed class PlainGridSong(string title, string artist, string time, bool liked)
{
    public string Title { get; set; } = title;

    public string Artist { get; } = artist;

    public string Time { get; } = time;

    public bool Liked { get; set; } = liked;
}

/// <summary>
/// The tenth plain themes (#243): a DataGrid of twenty songs, one selected at load below the fold, with an editable
/// title, a sortable time and a check box; and the first ten grouped by artist, in the light theme, with a height of
/// their own.
/// </summary>
[SamplePage("plain data grid", Order = 246)]
public partial class PlainDataGridPage : UserControl
{
    private static readonly string[] Titles =
    [
        "morning light", "harbour", "paper planes", "slow river", "north wind", "glass houses", "small hours",
        "lanterns", "salt and stone", "open road", "evergreen", "quiet storm", "copper sky", "the long way",
        "blue hour", "riverside", "wildflowers", "city lights", "last train", "homeward",
    ];

    private static readonly string[] Artists = ["the tides", "ada lane", "north & co", "mira"];

    public PlainDataGridPage()
    {
        InitializeComponent();

        List<PlainGridSong> songs = Titles
            .Select((title, i) => new PlainGridSong(title, Artists[i % Artists.Length], $"{3 + i % 3}:{(i * 17) % 60:00}", i % 4 == 1))
            .ToList();
        Songs.ItemsSource = songs;
        // After its items: DataGrid drops a selection set before it has them.
        Songs.SelectedIndex = 14;

        var grouped = new DataGridCollectionView(songs.Take(10).ToList());
        grouped.GroupDescriptions.Add(new DataGridPathGroupDescription(nameof(PlainGridSong.Artist)));
        LightSongs.ItemsSource = grouped;

        void Update() => Selection.Text = Songs.SelectedItem is PlainGridSong song ? "selected: " + song.Title : "nothing selected";
        Update();
        Songs.SelectionChanged += (_, _) => Update();
    }
}
