// ============================================================
// ManageFiles.xaml.cs
// ------------------------------------------------------------
// The Manage Files window (Andy, 2026-12-30): a tab for each stage a
// title goes through, the files in that stage's folder, and what has been
// done with each. Ticked ones are restored to be worked on again, or
// deleted for good. ManagedFiles has the folders and does the work.
//
// Each tab remembers its folder (AppSettings.ManageFolders). ISOs starts
// at the Backup folder used last. Transferred is a folder inside the
// Transcodes one, so it has no Browse.
// ============================================================

using System.ComponentModel;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;

namespace TranscodeTools;

public partial class ManageFiles : Window
{
    private readonly RipView _rip;
    private List<ManagedItem> _items = [];

    // A read that ends after another tab was chosen is dropped.
    private int _readTicket;

    // Files are being moved or deleted: the window stays until it is done.
    private bool _working;

    // Whether files Remux or Transcode list were moved or deleted.
    public bool FoldersChanged { get; private set; }

    public ManageFiles(Window owner, RipView rip)
    {
        _rip = rip;
        InitializeComponent();
        Owner = owner;
        ListFill.Attach(ItemList, TitleColumn);
        StageTabs.SelectedIndex = 0;
    }

    private FileStage Stage => (FileStage)StageTabs.SelectedIndex;

    // The setting a tab's folder is kept under: Transferred shares Transcodes'.
    private string FolderKey => $"{(Stage == FileStage.Transferred ? FileStage.Transcodes : Stage)}";

    private string Folder =>
        AppSettings.Instance.ManageFolders.GetValueOrDefault(FolderKey) ??
        (Stage == FileStage.Isos ? AppSettings.Instance.RecentRipBackupFolders.FirstOrDefault() : null) ?? "";

    private List<ManagedItem> TickedItems => _items.Where(i => i.Ticked).ToList();

    // ── The list ─────────────────────────────────────────────────────

    private async void StageTabs_SelectionChanged(object sender, SelectionChangedEventArgs e) => await ReadAsync();

    private async void Browse_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFolderDialog { Title = $"Select {((TabItem)StageTabs.SelectedItem).Header} Folder", InitialDirectory = Folder };
        if (dialog.ShowDialog(this) != true) return;

        AppSettings.Instance.ManageFolders[FolderKey] = dialog.FolderName;
        AppSettings.Instance.Save();
        await ReadAsync();
    }

    private async Task ReadAsync()
    {
        int ticket = ++_readTicket;
        var (stage, folder) = (Stage, Folder);

        BrowseButton.Visibility = stage == FileStage.Transferred ? Visibility.Hidden : Visibility.Visible;
        FolderText.Text = folder.Length == 0 ? stage == FileStage.Transferred ? "Choose the Transcodes folder first" : "None chosen"
                        : stage == FileStage.Transferred ? Path.Combine(folder, ManagedFiles.TransferredFolderName)
                        : folder;
        Show([]);
        if (folder.Length == 0) return;

        StatusText.Text = "Reading...";
        try
        {
            // Asked on this thread, which owns Rip mode's lists.
            var inUse = _rip.DiscsInUse(folder);
            var items = await Task.Run(() => ManagedFiles.List(stage, folder, inUse.Contains));
            if (ticket == _readTicket) Show(items);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            if (ticket == _readTicket) StatusText.Text = $"The folder could not be read: {ex.Message}";
        }
    }

    private void Show(List<ManagedItem> items)
    {
        _items = items;
        foreach (var item in items) item.PropertyChanged += (_, _) => ShowTicked();
        ItemList.ItemsSource = items;
        ShowTicked();
    }

    // The count, and which buttons can be used.
    private void ShowTicked()
    {
        var ticked = TickedItems;
        StatusText.Text = ticked.Count > 0
            ? $"{ticked.Count} selected, {ManagedFiles.SizeText(ticked.Sum(i => i.Bytes))}"
            : $"{_items.Count} listed, {ManagedFiles.SizeText(_items.Sum(i => i.Bytes))}";

        DeleteButton.IsEnabled    = ticked.Count > 0;
        RestoreButton.IsEnabled   = ticked.Count > 0 && ticked.All(i => i.CanRestore);
        RestoreButton.ToolTip     = $"Moves finished files back out of {(Stage >= FileStage.Transcodes ? ManagedFiles.TransferredFolderName : DiscStore.CompletedFolderName)}.";
        SelectAllButton.IsEnabled = _items.Any(i => i.CanTick);
        SelectAllButton.Content   = AllTicked ? "Select None" : "Select All";
    }

    private bool AllTicked => _items.Any(i => i.CanTick) && _items.Where(i => i.CanTick).All(i => i.Ticked);

    private void SelectAll_Click(object sender, RoutedEventArgs e)
    {
        var tick = !AllTicked;
        foreach (var item in _items.Where(i => i.CanTick)) item.Ticked = tick;
    }

    // ── Restore and Delete ───────────────────────────────────────────

    private async void Restore_Click(object sender, RoutedEventArgs e)
    {
        var (stage, folder) = (Stage, Folder);
        await RunAsync("Restoring", TickedItems, item => ManagedFiles.Restore(stage, folder, item));
    }

    private async void Delete_Click(object sender, RoutedEventArgs e)
    {
        var ticked = TickedItems;
        if (!ConfirmDialog.Show(this, DeleteQuestion(ticked), "Delete", "Delete", cancelIsDefault: true)) return;
        await RunAsync("Deleting", ticked, ManagedFiles.Delete);
    }

    // The files not done yet come first, under their status, since those are
    // the ones not to delete by mistake.
    private static string DeleteQuestion(List<ManagedItem> items)
    {
        var lines = items.OrderBy(i => i.Done).GroupBy(i => i.Status)
            .SelectMany(group => group.Select(i => $"    {i.Title}").Prepend($"{group.Key}:"))
            .ToList();
        var listed = string.Join("\n", lines.Take(FileListing.MaxLines)) +
                     (lines.Count > FileListing.MaxLines ? "\n    …and more" : "");
        return $"Delete {(items.Count == 1 ? "this" : $"these {items.Count}")} " +
               $"({ManagedFiles.SizeText(items.Sum(i => i.Bytes))})? This can't be undone.\n\n{listed}";
    }

    private async Task RunAsync(string doing, List<ManagedItem> items, Action<ManagedItem> work)
    {
        var (stage, folder) = (Stage, Folder);
        var problems = new List<string>();
        var changed  = new List<ManagedItem>();

        _working = true;
        ((UIElement)Content).IsEnabled = false;
        for (int i = 0; i < items.Count; i++)
        {
            StatusText.Text = $"{doing} {i + 1} of {items.Count}: {items[i].Title}";
            try
            {
                // Rip mode may have started on the disc since it was listed.
                if (stage == FileStage.Isos && !items[i].CanRestore &&
                    _rip.DiscsInUse(folder).Contains(Path.GetFileNameWithoutExtension(items[i].Path)))
                    throw new IOException("It is in use in Rip mode.");
                await Task.Run(() => work(items[i]));
                changed.Add(items[i]);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                problems.Add($"{items[i].Title}: {ex.Message}");
            }
        }
        ((UIElement)Content).IsEnabled = true;
        _working = false;

        if (stage == FileStage.Isos)
            _rip.BackupsChanged(folder, changed.Select(i => Path.GetFileNameWithoutExtension(i.Path)));
        else
            FoldersChanged = true;

        await ReadAsync();
        if (problems.Count > 0)
            MessageDialog.Show(this, $"These had a problem:\n\n{string.Join("\n", problems.Take(FileListing.MaxLines))}",
                "Manage Files", DialogIcon.Warning);
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        e.Cancel = _working;
        base.OnClosing(e);
    }
}
