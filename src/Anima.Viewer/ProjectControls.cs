using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Win32;

namespace Anima.Viewer;

public partial class MainWindow
{
    private const string ProjectFilter = "Anima project|*.anima.json";
    private readonly DispatcherTimer autosave = new() { Interval = TimeSpan.FromSeconds(2) };
    private Guid projectId;
    private string projectName = "Untitled";
    private string? destination, digest;
    private bool dirty, saving, closing, restoring;
    private long edits;
    private CancellationTokenSource? verification;
    private double scrollOffset;
    private ProjectView? pendingPosition;

    private void InitializeProjects()
    {
        review.Edited += MarkDirty;
        autosave.Tick += async (_, _) =>
        {
            if (saving || indexing || choosing || restoring) return;
            autosave.Stop();
            if (dirty && destination != null) await SaveTo(destination, true);
        };
        // Layout and ScrollIntoView also raise ScrollChanged. Track the offset
        // there, but only user navigation may dirty a freshly restored project.
        Files.AddHandler(ScrollViewer.ScrollChangedEvent,
            new ScrollChangedEventHandler((_, e) => scrollOffset = e.VerticalOffset));
        Files.PreviewMouseWheel += (_, _) => NavigationChanged();
        Files.AddHandler(ScrollBar.ScrollEvent, new ScrollEventHandler((_, _) => NavigationChanged()));
        foreach (var box in new[] { Auto, HideSame, HideRejected, ShowDetails })
            box.Click += (_, _) => NavigationChanged();
        SizeSlider.ValueChanged += (_, _) => NavigationChanged();
        Closing += async (_, e) =>
        {
            if (closing) return;
            e.Cancel = true;
            if (saving || restoring || choosing || indexing)
            {
                Status.Text = "Wait for the current operation before closing";
                return;
            }
            if (!await LeaveProject()) return;
            closing = true;
            autosave.Stop();
            verification?.Cancel();
            StopScan();
            _ = Dispatcher.InvokeAsync(Close);
        };
    }

    private bool ProjectShortcut(KeyEventArgs e)
    {
        if (e.IsRepeat) return false;
        if (Keyboard.Modifiers == (ModifierKeys.Control | ModifierKeys.Shift) && e.Key == Key.S)
            SaveCopy(this, e);
        else if (Keyboard.Modifiers != ModifierKeys.Control) return false;
        else if (e.Key == Key.S) SaveProject(this, e);
        else if (e.Key == Key.O) ChooseProject(this, e);
        else if (e.Key == Key.N) NewProject(this, e);
        else return false;
        e.Handled = true;
        return true;
    }

    private void BeginSession(Review next)
    {
        autosave.Stop();
        verification?.Cancel();
        ReportVerification("");
        StopScan();
        ClearPreview();
        thumbnails.Clear();
        previous.Clear();
        review.Edited -= MarkDirty;
        pins.Clear();
        shortlist.Enter(null);
        relevant = null;
        batchCursor = null;
        BatchNotice.Visibility = Visibility.Collapsed;
        review = next;
        review.Edited += MarkDirty;
        destination = digest = requested = null;
        projectId = Guid.Empty;
        projectName = "Untitled";
        dirty = false;
        generation = 0;
        otherGame = false;
        pendingPosition = null;
        ProjectMessage("Save to enable autosave");
    }

    private void ProjectMessage(string message, bool error = false)
    {
        Title = $"Anima   ·   {projectName}{(dirty ? " *" : "")}";
        ProjectStatus.Text = $"{projectName}{(dirty ? " *" : "")}    ·    {message}";
        ProjectStatus.ToolTip = ProjectStatus.Text;
        ProjectStatus.Foreground = ColorOf(error || dirty ? "#FFC184" : "#75E3C2");
    }

    private void NavigationChanged()
    {
        if (!IsLoaded || updating || restoring || indexing) return;
        pendingPosition = null;
        if (destination != null || dirty || review.HasWork) MarkDirty();
    }

    private void MarkDirty()
    {
        edits++;
        dirty = true;
        ProjectMessage(destination == null ? "Unsaved · Save As…" : "Unsaved changes");
        autosave.Stop();
        if (destination != null) autosave.Start();
    }

    private async Task<bool> LeaveProject()
    {
        if (saving || restoring || choosing || indexing) return false;
        if (!dirty) return true;
        autosave.Stop();
        var answer = MessageBox.Show(this, "Save changes before leaving this project?", "Anima",
            MessageBoxButton.YesNoCancel, MessageBoxImage.Question);
        if (answer == MessageBoxResult.Yes && await Save(false)) return true;
        if (answer == MessageBoxResult.No) return true;
        if (destination != null) autosave.Start();
        return false;
    }

    private Guid ReferenceFor(int slot) => slot > 0 ? sources[slot - 1].Provider.Reference : Guid.Empty;
    private int Slot(Guid key) => sources.FindIndex(s => s.Provider.Reference == key) + 1;

    internal ProjectView CurrentView() => (pendingPosition ?? new ProjectView(
        (string?)Queue.SelectedItem ?? Queues[0], (Categories.SelectedItem as Category)?.Name ?? "All categories",
        Folder.SelectedIndex > 0 ? (string)Folder.SelectedItem : "", Search.Text,
        ReferenceFor(FilterId), pins.FirstOrDefault(), page, Selected?.Key, scrollOffset, SizeSlider.Value,
        HideSame.IsChecked == true, HideRejected.IsChecked == true, Auto.IsChecked == true,
        Inspect.IsVisible, ShowDetails.IsChecked == true, currentPath)) with {
            Panes = paneCount, ExtraPins = pins.Skip(1).ToArray(),
            Batch = batchCursor, Columns = relevant?.Select(ReferenceFor).ToArray()
        };

    private async void SaveProject(object sender, RoutedEventArgs e) => await Save(false);
    private async void SaveCopy(object sender, RoutedEventArgs e) => await Save(true);

    private async Task<bool> Save(bool copy)
    {
        if (saving || restoring || indexing || choosing) return false;
        if (root == null) { Status.Text = "Choose a base before saving"; return false; }
        if (!copy && destination != null) return await SaveTo(destination, false);
        var dialog = new SaveFileDialog
        {
            Filter = ProjectFilter, DefaultExt = ProjectFile.Extension, FileName = projectName + ProjectFile.Extension,
            Title = "Save outside game, source and output folders", OverwritePrompt = true
        };
        return dialog.ShowDialog(this) == true && await SaveTo(dialog.FileName, false);
    }

    private async Task<bool> SaveTo(string path, bool automatic)
    {
        if (root == null || saving || indexing || restoring) return false;
        autosave.Stop();
        saving = true;
        long version = edits;
        ProjectMessage("Saving…");
        try
        {
            bool same = string.Equals(destination, path, StringComparison.OrdinalIgnoreCase);
            if (!path.EndsWith(ProjectFile.Extension, StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("Choose a .anima.json filename.");
            string name = same ? projectName : Path.GetFileName(path)[..^ProjectFile.Extension.Length];
            var state = review.Snapshot;
            var view = CurrentView();
            var candidates = inputs.ToArray();
            var rows = items;
            var providers = sources;
            var baseline = root;
            bool isGame = game;
            int stamp = generation;
            var prior = digest;
            Guid owner = same && projectId != Guid.Empty ? projectId : Guid.NewGuid();
            digest = await Task.Run(() =>
            {
                string? expected = same ? prior : File.Exists(path) ? ProjectFile.Read(path, launchData: launchData).Digest : null;
                var data = ProjectData.Capture(name, baseline, isGame, providers, candidates, state, view, stamp, rows);
                return ProjectFile.Save(path, data with { ProjectId = owner }, expected, launchData);
            });
            if (!same) BuildRecord.Attach(items, []);
            projectId = owner;
            destination = path;
            projectName = name;
            if (version == edits)
            {
                dirty = false;
                ProjectMessage((automatic ? "Autosaved" : "Saved") + $"  {DateTime.Now:t}");
            }
            else MarkDirty();
            return !dirty;
        }
        catch (Exception ex)
        {
            dirty = true;
            var reason = ex switch
            {
                UnauthorizedAccessException => "Read-only or access denied",
                ArgumentException or InvalidDataException => ex.Message,
                _ => "Check the folder, free space or external changes"
            };
            ProjectMessage($"Save failed · {reason} · Use Save As", true);
            return false;
        }
        finally { saving = false; }
    }

    private async void NewProject(object sender, RoutedEventArgs e)
    {
        if (!await LeaveProject()) return;
        restoring = true;
        BeginSession(new Review());
        root = null;
        RootLabel.Text = "Choose a standalone base to begin";
        RootLabel.ToolTip = null;
        game = false;
        inputs.Clear();
        sources = [];
        items = [];
        RestoreView(ProjectView.Start);
        restoring = false;
    }

    private async void ChooseProject(object sender, RoutedEventArgs e) => await BrowseProject(false);
    private async void Recover(object sender, RoutedEventArgs e) => await BrowseProject(true);

    private async Task BrowseProject(bool backup)
    {
        var dialog = new OpenFileDialog { Filter = backup ? "Previous project|*.anima.json.bak" : ProjectFilter };
        if (!saving && !restoring && !indexing && dialog.ShowDialog(this) == true)
            await OpenProject(backup ? dialog.FileName[..^4] : dialog.FileName, backup);
    }

    internal async Task OpenProject(string path, bool backup)
    {
        if (saving || restoring || choosing || indexing) return;
        // Stage the complete replacement, including source references, while
        // the current review remains intact. Do not attach a backup to autosave.
        restoring = true;
        IsEnabled = false;
        ProjectMessage("Opening…");
        ProjectFile file;
        OpenedProject next;
        try
        {
            path = Path.GetFullPath(path);
            file = await Task.Run(() => ProjectFile.Read(path, backup, launchData));
            if (!Queues.Contains(ReviewFilters.QueueName(file.Data.View.Queue))) throw new InvalidDataException("Invalid review queue.");
            // Ask before indexing the saved installation or discarding the live review.
            string? active = game ? root : launchData;
            if (file.Data.DifferentGame(active) &&
                MessageBox.Show(this, $"Current game Data:\n{active}\n\nSaved game Data:\n{file.Data.Root}\n\n" +
                    "Open the saved location? A different launch root leaves the game baseline unresolved.",
                    "Different game installation", MessageBoxButton.YesNo, MessageBoxImage.Warning,
                    MessageBoxResult.No) != MessageBoxResult.Yes)
            {
                ProjectMessage("Open canceled");
                return;
            }
            var progress = new Progress<string>(message => { if (restoring) ProjectMessage(message); });
            next = await Task.Run(() =>
            {
                var opened = file.Data.Open(progress);
                if (!backup) LooseBuild.AttachForReview(opened.Rows, path, file.Data.ProjectId,
                    file.Data.Root, launchData, file.Data, progress);
                return opened;
            });
        }
        catch (Exception ex)
        {
            string reason = ex is InvalidDataException or ArgumentException ? ex.Message : "Check file and permissions.";
            ProjectMessage($"Open failed · {reason} · Try Recover", true);
            return;
        }
        finally { IsEnabled = true; restoring = false; }

        var beforePrompt = digest;
        if (!await LeaveProject())
        {
            if (!dirty) ProjectMessage("Open canceled");
            return;
        }
        if (!backup && beforePrompt != digest && string.Equals(destination, path, StringComparison.OrdinalIgnoreCase)
            && file.Digest != digest)
        {
            ProjectMessage("File changed · open again to reload", true);
            return;
        }
        restoring = true;
        BeginSession(next.Review);
        root = next.Data.Root;
        game = next.Data.Game;
        otherGame = next.Data.DifferentGame(launchData);
        RootLabel.Text = otherGame ? "Different game root   /   Baseline unresolved" : game ? "Game Data   /   Provider unknown" : $"Standalone   /   {ShortName(root)}";
        RootLabel.ToolTip = root;
        inputs.Clear();
        inputs.AddRange(next.Inputs);
        sources = next.Sources;
        items = next.Rows;
        generation = next.Data.Generation + 1;
        projectName = next.Data.Name;
        projectId = next.Data.ProjectId;
        if (!backup) { destination = path; digest = file.Digest; }
        dirty = backup;
        var view = next.Data.View;
        if (view.Queue == "New alternatives" && items.Any(row => row.Added == generation))
            view = view with { Columns = null, Page = 0 };
        RestoreView(view);
        ProjectMessage(backup ? "Recovered previous copy · Save As…" : "Opened · Autosave on");
        VerifyChoices();
        restoring = false;
    }

    private void BindSources(Guid filter, string? folder, string? category)
    {
        updating = true;
        Filter.ItemsSource = sources.Select(s => $"{s.Provider.Id:00}  " +
            (s.Provider.Error != null ? "Failed · " : "") + ShortName(s.Provider.Origin))
            .Prepend($"All providers   ·   {sources.Count}").ToArray();
        Filter.SelectedIndex = Slot(filter);
        UpdateLocate();
        Folder.ItemsSource = items.Select(r => r.Folder).Distinct().Order(StringComparer.Ordinal)
            .Prepend("All folders").ToArray();
        Folder.SelectedIndex = string.IsNullOrEmpty(folder) ? 0 : Math.Max(0, Folder.Items.IndexOf(folder));
        UpdateCounts(category);
        updating = false;
    }

    private void RestoreView(ProjectView view)
    {
        updating = true;
        paneCount = view.Panes;
        PaneCount.SelectedItem = paneCount;
        batchCursor = view.Batch;
        relevant = view.Columns?.Select(Slot).Where(id => id > 0).ToArray();
        pins.Clear();
        if (view.Pin != Guid.Empty) pins.Add(view.Pin);
        pins.AddRange(view.ExtraPins ?? []);
        page = view.Page;
        Queue.SelectedItem = ReviewFilters.QueueName(view.Queue);
        Search.Text = view.Search;
        SizeSlider.Value = view.Size;
        HideSame.IsChecked = view.Collapse;
        HideRejected.IsChecked = view.HideExcluded;
        Auto.IsChecked = view.Advance;
        ShowDetails.IsChecked = view.Maps;
        Overview.Visibility = Visibility.Visible;
        Inspect.Visibility = Visibility.Collapsed;
        LayoutChrome();
        Mode.Content = "Inspect  ·  Space";
        BindSources(view.Filter, view.Folder, view.Category);
        // A hash-dependent queue may be empty until the first verification or scan.
        pendingPosition = view.Focus != null && Queue.SelectedIndex is 2 or 3 or 7 or 8 or 11 or 12 ? view : null;
        FilterPaths(view.Focus, strict: pendingPosition != null, resume: view);
    }

    private void RefreshQueue()
    {
        var view = CurrentView();
        FilterPaths(view.Focus, resume: view);
    }

    private void RestorePosition(ProjectView view)
    {
        pendingPosition = null;
        updating = true;
        try
        {
            requested = view.Inspect ? view.Map : null;
            if (view.Inspect && !Inspect.IsVisible) SetInspect(true);
            else OpenSelected();
            scrollOffset = view.Scroll;
            Files.UpdateLayout();
            FindScroll(Files)?.ScrollToVerticalOffset(view.Scroll);
        }
        finally { requested = null; updating = false; }
    }

    private static ScrollViewer? FindScroll(DependencyObject node)
    {
        if (node is ScrollViewer viewer) return viewer;
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(node); i++)
            if (FindScroll(VisualTreeHelper.GetChild(node, i)) is { } child) return child;
        return null;
    }

    private async void VerifyChoices()
    {
        verification?.Cancel();
        using var job = new CancellationTokenSource();
        verification = job;
        string baseline = root!;
        var work = items.Select(row => (Row: row, Pick: review.Get(row.Key)))
            .Where(x => x.Pick?.Group != null || x.Pick?.Exceptions.Count > 0).ToArray();
        foreach (var pair in work) pair.Row.Checking = true;
        UpdateDecision();
        int count = 0;
        ReportVerification("");
        try
        {
            IProgress<int> progress = new Progress<int>(number =>
            {
                if (verification == job && !job.IsCancellationRequested)
                    ReportVerification($"Revalidating sources · choice {number:N0} / {work.Length:N0}");
            });
            var pending = new Queue<(TextureSet Row, Decision? Pick)>(work);
            while (pending.Count > 0)
            {
                var batch = new (TextureSet Row, Decision? Pick)[Math.Min(12, pending.Count)];
                for (int i = 0; i < batch.Length; i++) batch[i] = pending.Dequeue();
                var results = await Task.Run(() => batch.Select((pair, i) =>
                {
                    progress.Report(count + i + 1);
                    return pair.Row.Revalidate(baseline, pair.Pick!, job.Token);
                }).ToArray());
                if (job.IsCancellationRequested) return;
                foreach (var (pair, reads) in batch.Zip(results))
                {
                    var current = review.Get(pair.Row.Key);
                    if (pair.Row.FinishVerification(pair.Pick!, current, reads)) count++;
                    else if (current?.Group != null || current?.Exceptions.Count > 0)
                        pending.Enqueue((pair.Row, current));
                    else pair.Row.Checking = false;
                }
                ScheduleStats();
            }
            if (work.Length == 0) return;
            int changed = work.Count(p => Stale(p.Row));
            ReportVerification($"Checked {count:N0}   ·   {changed:N0} changed or unavailable", changed > 0);
            if (Queue.SelectedIndex is 0 or 3 or 8 or 11 or 12 or 13) RefreshQueue();
            else { UpdateCounts(); RefreshStats(Files.Items.Count); UpdateDecision(); }
            foreach (var grid in realized.Where(g => g.DataContext is TextureSet row && review.Get(row.Key) != null).ToArray())
                Populate(grid);
        }
        catch (OperationCanceledException) { }
        catch (Exception) { ReportVerification("Verification interrupted · refresh to retry", true); }
        finally { if (verification == job) verification = null; }
    }
}
