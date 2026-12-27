using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Microsoft.Win32;

namespace Anima.Viewer;

public partial class MainWindow : Window
{
    private string? root;
    private bool game;
    private string? launchData;
    private bool otherGame;
    private readonly List<Candidate> inputs = [];
    private List<TextureSource> sources = [];
    private readonly List<Image> images = [];
    private double zoom = 1;
    private Vector offset;
    private Point? anchor;
    private int revision;
    private bool indexing;
    private readonly SemaphoreSlim loader = new(1);
    private CancellationTokenSource? previewJob;
    private readonly System.Windows.Threading.DispatcherTimer detailTimer = new()
        { Interval = TimeSpan.FromMilliseconds(180) };
    private Size surface;

    public MainWindow()
    {
        InitializeComponent();
        PaneCount.ItemsSource = Enumerable.Range(2, 5);
        PaneCount.SelectedItem = paneCount;
        SizeChanged += (_, _) => LayoutChrome();
        DpiChanged += (_, _) => QueueDetail();
        detailTimer.Tick += (_, _) =>
        {
            detailTimer.Stop();
            if (Selected != null && currentPath != null && !choosing && Inspect.IsVisible &&
                visiblePreviews.Any(p => p.NeedsDetail(PreviewBounds())))
                LoadPath(Selected, currentPath, true);
        };
        Queue.ItemsSource = Queues;
        Queue.SelectedIndex = 0;
        UpdateDecision();
        InitializeProjects();
        Loaded += async (_, _) =>
        {
            if (Width > SystemParameters.WorkArea.Width || Height > SystemParameters.WorkArea.Height)
                WindowState = WindowState.Maximized;
            var args = Environment.GetCommandLineArgs();
            if (args is [_, "--project", var project])
            {
                await OpenProject(project, false);
                return;
            }
            string? first = null;
            for (int i = 1; i < args.Length; i += 2)
            {
                if (i + 1 >= args.Length) { Status.Text = "Missing argument"; return; }
                string value = args[i + 1];
                switch (args[i])
                {
                    case "--base" or "--game-root" when root == null:
                        if (!SetRoot(value, args[i] == "--game-root")) return;
                        if (game) launchData = root;
                        break;
                    case "--source": inputs.Add(new(value)); break;
                    case "--path" when i >= 3 && args[i - 2] == "--source":
                        inputs[^1] = inputs[^1] with { Relative = value };
                        break;
                    case "--only" when TextureSource.IsDds(value):
                        first = value;
                        requested = value.ToLowerInvariant().Replace('/', '\\');
                        break;
                    default: Status.Text = "Unknown or duplicate option"; return;
                }
            }
            if (root != null) await Index(first == null ? null : TextureSource.Stem(first.ToLowerInvariant().Replace('/', '\\')));
            else if (inputs.Count != 0) Status.Text = "Choose a base to load these sources";
        };
    }

    private bool SetRoot(string path, bool isGame)
    {
        string next;
        try { next = Inspector.Root(path, isGame); }
        catch (Exception) { Status.Text = "Cannot open this root. Check the path and permissions."; return false; }
        if (root != next || game != isGame)
        {
            BeginSession(new Review());
            items = [];
            previous.Clear();
        }
        root = next;
        game = isGame;
        otherGame = false;
        RootLabel.Text = game ? "Game Data   /   Provider unknown" : $"Standalone   /   {ShortName(root)}";
        RootLabel.ToolTip = root;
        return true;
    }

    private static string ShortName(string path) => Path.GetFileName(Path.TrimEndingDirectorySeparator(path));

    private async void ChooseBase(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFolderDialog { Title = "Choose standalone asset root" };
        if (!indexing && !saving && dialog.ShowDialog(this) == true &&
            (dialog.FolderName == root && !game || await LeaveProject()) && SetRoot(dialog.FolderName, false))
        {
            await Index();
            MarkDirty();
        }
    }

    private async void ChooseSource(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFolderDialog { Title = "Choose a mod folder" };
        if (!indexing && dialog.ShowDialog(this) == true) await Add([dialog.FolderName]);
    }

    private async void ChooseFiles(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog { Multiselect = true, Filter = "Texture sources|*.dds;*.bsa" };
        if (!indexing && dialog.ShowDialog(this) == true) await Add(dialog.FileNames);
    }

    private async void DropFiles(object sender, DragEventArgs e)
    {
        if (!indexing && e.Data.GetData(DataFormats.FileDrop) is string[] files)
            await Add(files);
    }

    private async Task Add(string[] paths)
    {
        if (root == null) { Status.Text = "Choose a base first"; return; }
        List<Candidate> additions = [];
        foreach (string path in paths)
        {
            string? target = null;
            if (TextureSource.IsDds(path))
            {
                target = Microsoft.VisualBasic.Interaction.InputBox(
                    $"Map {ShortName(path)} to a relative DDS path", "Anima",
                    Selected?.Base ?? ShortName(path));
                if (target.Length == 0) continue;
            }
            additions.Add(new(path, target));
        }
        if (additions.Count > 0) await Index(Selected?.Key, additions);
    }

    private async void Refresh(object sender, RoutedEventArgs e) => await Index(Selected?.Key);

    private async void LocateInput(object sender, RoutedEventArgs e)
    {
        if (indexing || FilterId == 0) return;
        var provider = sources[FilterId - 1].Provider;
        if (provider.Error == null || provider.Parent != null) return;
        int slot = sources.Take(FilterId - 1).Count(s => s.Provider.Parent == null);
        string path;
        if (provider.Kind == "folder")
        {
            var picker = new OpenFolderDialog { Title = "Locate moved mod folder" };
            if (picker.ShowDialog(this) != true) return;
            path = picker.FolderName;
        }
        else
        {
            var picker = new OpenFileDialog { Filter = provider.Kind == "dds" ? "DDS|*.dds" : "SSE BSA|*.bsa" };
            if (picker.ShowDialog(this) != true) return;
            path = picker.FileName;
        }
        var replacement = inputs.ToArray();
        replacement[slot] = replacement[slot] with { Origin = path };
        await Index(Selected?.Key, relocation: (slot, replacement));
    }

    private void UpdateLocate()
    {
        Locate.Visibility = FilterId > 0 && sources[FilterId - 1].Provider is { Error: not null, Parent: null }
            ? Visibility.Visible : Visibility.Collapsed;
    }

    private static readonly string[] Queues = ["Needs review", "New alternatives", "Multiple distinct conflicts",
        "Changed sources", "Incomplete sets", "Deferred", "Selected", "Identical", "Unresolved", "All textures",
        "Competing providers", "Baseline differences", "Needs attention", "Unscanned"];
    private record Category(string Name, string Counts, string Remaining);
    private TextureSet[] items = [], scope = [];
    private TextureSet? Selected => Files.SelectedItem as TextureSet;
    private int FilterId => Math.Max(0, Filter.SelectedIndex);
    private int page, generation;
    private string? requested;
    private bool updating;
    private CancellationTokenSource? scan;
    private readonly Dictionary<string, Bundle[]> previous = [];

    private async Task Index(string? first = null, List<Candidate>? additions = null,
        (int Slot, Candidate[] Inputs)? relocation = null)
    {
        if (root == null || indexing || restoring || choosing) return;
        indexing = true;
        StopScan();
        ClearPreview();
        Sidebar.IsEnabled = Files.IsEnabled = false;
        Status.Text = "Indexing candidate names…";
        var category = (Categories.SelectedItem as Category)?.Name;
        string? folder = Folder.SelectedItem as string;
        pendingPosition = null;
        var old = items.ToDictionary(r => r.Key);
        int count = sources.Count;
        Guid filterKey = ReferenceFor(FilterId);
        var state = review.Snapshot;
        var project = destination;
        var owner = projectId;
        try
        {
            var progress = new Progress<string>(message => { if (indexing) Status.Text = message; });
            var indexed = await Task.Run(() =>
            {
                Inspector.Root(root);
                IReadOnlyList<Candidate> candidates = relocation is { } move ? move.Inputs : inputs;
                var providers = additions != null ? sources.Concat(TextureSource.Index(additions, count, progress)).ToList()
                    : count == 0 ? TextureSource.Index(inputs, progress: progress) : TextureSource.Refresh(candidates, sources, progress);
                if (relocation is { } target)
                {
                    var source = providers.Where(s => s.Provider.Parent == null).ElementAt(target.Slot);
                    if (source.Provider.Error != null)
                        throw new ArgumentException("Cannot open replacement. Original input retained.");
                }
                ProjectData.Identify(providers);
                var rows = ProjectData.Group(providers, state);
                LooseBuild.AttachForReview(rows, project, owner, root, launchData, progress: progress);
                return (providers, rows);
            });
            if (relocation is { } located) inputs[located.Slot] = located.Inputs[located.Slot];
            if (additions != null)
            {
                if (count == 0) inputs.Clear(); // Discard only a failed initial command line.
                inputs.AddRange(additions);
            }
            generation++;
            if (additions == null)
            {
                previous.Clear();
                thumbnails.Clear();
            }
            bool interrupted = verification != null;
            verification?.Cancel();
            sources = indexed.providers;
            shortlist.Enter(null);
            items = indexed.rows;
            if (owner != projectId) BuildRecord.Attach(items, []);
            foreach (var row in items)
            {
                if (old.TryGetValue(row.Key, out var prior))
                {
                    row.Added = prior.Added;
                    row.AddedSources.UnionWith(prior.AddedSources);
                    if (additions == null)
                    {
                        if (prior.Results.Count > 0 && review.Get(row.Key)?.Group == null) previous[row.Key] = prior.Results.Values.ToArray();
                    }
                    else
                    {
                        row.Changed = prior.Changed;
                        row.ChangedSources.UnionWith(prior.ChangedSources);
                        foreach (var pair in prior.Results) row.Results.Add(pair.Key, pair.Value);
                    }
                }
                if (count > 0)
                {
                    var added = row.Sources.Values.Where(s => prior == null ||
                        !prior.Sources.Values.Any(p => p.Provider.Reference == s.Provider.Reference))
                        .Select(s => s.Provider.Reference).ToArray();
                    if (added.Length > 0)
                    {
                        row.Added = generation;
                        row.AddedSources.Clear();
                        row.AddedSources.UnionWith(added);
                    }
                }
            }
            relevant = null;
            BindSources(filterKey, folder, category);
            if (requested != null && first != null && !sources.Any(s => s.Contains(requested)))
                first = "";
            FilterPaths(first, strict: requested != null);
            requested = null;
            if (count > 0 || additions != null) MarkDirty();
            if (additions == null || interrupted) VerifyChoices();
        }
        catch (Exception ex)
        {
            Status.Text = ex is ArgumentException ? ex.Message : "Index failed · check paths and refresh";
            // The previous index and decisions remain available for a retry.
            OpenSelected();
        }
        finally { indexing = updating = false; Sidebar.IsEnabled = Files.IsEnabled = true; }
    }

    private void StopScan()
    {
        scan?.Cancel();
        scan = null;
        Scan.Content = "Scan scope";
    }

    private void Accept(TextureSet row, Bundle result)
    {
        if (previous.TryGetValue(row.Key, out var before) &&
            before.FirstOrDefault(b => b.Source.Error == null && b.Source.Identity == result.Source.Identity && b.Source.Kind == result.Source.Kind) is Bundle prior &&
            !prior.SameRead(result))
        {
            row.Changed = true;
            row.ChangedSources.Add(result.Source.Id);
        }
        row.Accept(result);
    }

    private int[] Candidates(TextureSet row) => FilterId == 0 ? row.Sources.Keys.ToArray() : [FilterId];

    private async void ScanScope(object sender, RoutedEventArgs e)
    {
        if (scan != null)
        {
            StopScan();
            RefreshStats(Files.Items.Count);
            Redraw();
            Status.Text = "Scan canceled · partial results retained";
            return;
        }
        if (root == null || scope.Length == 0 || indexing || choosing) return;
        using var job = new CancellationTokenSource();
        scan = job;
        Scan.Content = "Cancel scan";
        string baseRoot = root;
        var requests = scope.Select(row => (row, ids: Candidates(row))).ToArray();
        int finished = 0;
        try
        {
            foreach (var chunk in requests.Chunk(32))
            {
                ScanInfo.Text = $"Checking {finished:N0} of {requests.Length:N0}";
                var batch = await Task.Run(() => chunk.Select(x => (x.row, results: x.ids.Prepend(0)
                    .Select(id => x.row.Read(baseRoot, id, job.Token)).ToArray())).ToArray());
                if (job.IsCancellationRequested) return;
                foreach (var entry in batch)
                    foreach (var result in entry.results) Accept(entry.row, result);
                finished += batch.Length;
            }
            RefreshQueue();
            foreach (var grid in realized.ToArray()) Populate(grid);
        }
        catch (OperationCanceledException) { }
        catch (Exception) { ScanInfo.Text = "Scan failed · refresh inputs"; }
        finally { if (scan == job) { StopScan(); RefreshStats(Files.Items.Count); } }
    }

    private bool IsNew(TextureSet row) => row.Added > (review.Get(row.Key)?.Generation ?? 0);
    private bool Stale(TextureSet row) => row.Changed || row.Stale(review.Get(row.Key));
    private bool Done(TextureSet row)
    {
        if (otherGame) return false;
        var choice = review.Get(row.Key);
        if (choice == null) return !IsNew(row) && row.Results.Count == row.Sources.Count + 1 &&
            row.Results.TryGetValue(0, out var current) && !row.Changed &&
            row.Sources.Keys.All(id => row.Results.TryGetValue(id, out var data) && data.Duplicate(current));
        return !IsNew(row) && row.Resolved(choice) && (!game || row.Results[0].Hash(row.Base) != null);
    }

    private bool Matches(TextureSet row)
    {
        var decision = review.Get(row.Key);
        switch (Queue.SelectedIndex)
        {
            case 0:
                if (IsNew(row) || Stale(row)) return true;
                if (!otherGame && decision == null && Identical(row)) return false;
                return !Done(row) && decision?.Deferred != true;
            case 1: return IsNew(row);
            case 3: return Stale(row);
            case 5: return decision?.Deferred == true;
            case 6: return decision?.Group != null || decision?.Exceptions.Count > 0;
            case 8: return otherGame || row.Results.TryGetValue(0, out var current) && current.Hash(row.Base) == null;
            case 9: return true;
            case 10: return ReviewFilters.Competing(row);
            case 11: return ReviewFilters.Differs(row, Candidates(row), game, otherGame);
            case 12: return Stale(row) || ReviewFilters.Attention(row, Candidates(row), decision, game, otherGame);
            case 13: return !ReviewFilters.Scanned(row, FilterId);
        }
        var ids = Candidates(row);
        var results = ids.Where(row.Results.ContainsKey).Select(id => row.Results[id]).ToArray();
        if (Queue.SelectedIndex == 4)
            return ids.Any(id => ReviewFilters.Incomplete(row, id));
        if (Queue.SelectedIndex == 2)
            return results.Where(b => b.Maps.Values.All(s => s.Sha256 != null))
                .Select(b => string.Join('|', b.Maps.Select(m => m.Key + m.Value.Sha256))).Distinct().Skip(1).Any();
        return Identical(row);
    }

    private bool Identical(TextureSet row)
    {
        if (otherGame || !row.Results.TryGetValue(0, out var baseline) || Stale(row)) return false;
        return row.Sources.Count != 0 && Candidates(row).All(id => row.Results.TryGetValue(id, out var data) && data.Duplicate(baseline));
    }

    private void UpdateCounts(string? active = null)
    {
        bool saved = updating;
        updating = true;
        active ??= (Categories.SelectedItem as Category)?.Name;
        Category Stats(string name, IEnumerable<TextureSet> rows)
        {
            int total = rows.Count(), done = rows.Count(Done);
            return new(name, $"{done:N0} / {total - done:N0}", $"{total - done:N0} remaining");
        }
        var all = Stats("All categories", items);
        var choices = items.GroupBy(r => r.Category).OrderBy(g => g.Key).Select(g => Stats(g.Key, g)).Prepend(all).ToArray();
        if (!Categories.Items.Cast<Category>().SequenceEqual(choices))
            Categories.ItemsSource = choices;
        Categories.SelectedItem = choices.FirstOrDefault(c => c.Name == active) ?? all;
        Categories.ScrollIntoView(Categories.SelectedItem);
        Progress.Text = $"{items.Count(Done):N0} / {items.Length:N0} sets resolved";
        updating = saved;
    }

    private void ScopeChanged(object sender, RoutedEventArgs e)
    {
        if (!IsLoaded || updating || indexing) return;
        NavigationChanged();
        StopScan();
        relevant = null;
        page = 0;
        if (sender == Filter) UpdateLocate();
        FilterPaths(Selected?.Key);
    }

    private void QueueChanged(object sender, SelectionChangedEventArgs e)
    {
        if (IsLoaded && !updating && !indexing) { NavigationChanged(); relevant = null; page = 0; FilterPaths(Selected?.Key); }
    }

    private void FilterPaths(string? target = null, bool strict = false, ProjectView? resume = null)
    {
        UpdateCounts();
        string category = ((Category)Categories.SelectedItem).Name;
        string folder = Folder.SelectedItem as string ?? "";
        string search = Search.Text.Trim().Replace('/', '\\');
        scope = items.Where(row => (FilterId == 0 || row.Sources.ContainsKey(FilterId)) &&
            (Categories.SelectedIndex == 0 || row.Category == category) &&
            (Folder.SelectedIndex <= 0 || row.Folder == folder || row.Folder.StartsWith(folder + "\\", StringComparison.Ordinal)) &&
            (search.Length == 0 || row.Key.Contains(search, StringComparison.OrdinalIgnoreCase) || Candidates(row).Any(id => row.Members(row.Sources[id]).Any(p => p.Contains(search, StringComparison.OrdinalIgnoreCase))))).ToArray();
        var visible = scope.Where(Matches).ToArray();
        var pick = visible.FirstOrDefault(r => r.Key == target) ?? (strict ? null : visible.FirstOrDefault());
        if (relevant == null && visible.Length != 0 && FilterId == 0)
        {
            bool narrowed = search.Length != 0 || Categories.SelectedIndex > 0 || Folder.SelectedIndex > 0;
            relevant = narrowed || Queue.SelectedIndex != 9
                ? ProviderColumns.Rank(visible, review, Queue.SelectedIndex == 1, pick) : [];
        }
        Heading.Text = Queue.SelectedItem?.ToString() ?? "";
        RefreshStats(visible.Length);
        UpdateHeaders();
        updating = true;
        Files.SelectedItem = null;
        Files.ItemsSource = visible;
        Files.SelectedItem = pick;
        bool matched = resume != null && pick != null && pick.Key == resume.Focus;
        if (pick != null && !matched) Files.ScrollIntoView(pick);
        if (pick == null && Inspect.IsVisible) SetInspect(false);
        updating = false;
        Status.Text = sources.Any(s => s.Provider.Error != null) ? "Provider unavailable · see provider list and refresh to retry" :
            strict && pick == null ? "No matching candidate path" :
            items.Length == 0 ? "Set a base, then drop folders, mapped DDS files or SSE archives" :
            pick == null ? "No matches · scan this scope or change filters" :
            "1–6  Select column     ↑ ↓  Move     Space  Inspect     D  Defer     Ctrl+Z / Y  Undo / Redo";
        if (matched) RestorePosition(resume!);
        else OpenSelected();
    }

    private void RefreshStats(int count)
    {
        string category = (Categories.SelectedItem as Category)?.Name ?? "All categories";
        string units = count == 1 ? "set" : "sets";
        Count.Text = $"{count:N0} {units}   ·   {category}   ·   {scope.Count(r => !Done(r)):N0} remaining in scope";
        if (scan != null) return;
        int scanned = scope.Count(r => ReviewFilters.Scanned(r, FilterId));
        ScanInfo.Text = $"{scanned:N0} checked · {scope.Length - scanned:N0} unscanned";
    }

    private bool statsPending;
    private async void ScheduleStats()
    {
        if (statsPending) return;
        statsPending = true;
        await Task.Delay(180);
        statsPending = false;
        if (!indexing && !updating && scan == null)
        {
            RefreshStats(Files.Items.Count);
            UpdateCounts();
        }
    }

    private int[]? relevant;
    private int[][] columnPages = [[0]];
    private int[] PageIds() => columnPages[Math.Clamp(page, 0, columnPages.Length - 1)];
    private int[] Columns() => shortlist.Visible(PageIds(), ReferenceFor);

    private void ClearPreview()
    {
        SelectionNotice("");
        revision++;
        previewJob?.Cancel();
        detailTimer.Stop();
        currentPath = null;
        visiblePreviews.Clear();
        Panes.Children.Clear();
        Maps.Children.Clear();
        images.Clear();
    }

    private void Navigate(object sender, SelectionChangedEventArgs e)
    {
        if (!updating) { NavigationChanged(); OpenSelected(); }
    }

    private void OpenSelected()
    {
        shortlist.Enter(Inspect.IsVisible ? Selected?.Key : null);
        UpdateHidden();
        ClearPreview();
        UpdateDecision();
        if (Inspect.IsVisible && Selected is TextureSet row)
            ShowPath(row, requested ?? (row.Sources.Values.Any(s => s.Contains(row.Base)) ? row.Base :
                row.Sources.Values.SelectMany(row.Members).FirstOrDefault() ?? row.Base));
    }

    private void PreviousPage(object sender, RoutedEventArgs e) { page--; NavigationChanged(); Redraw(); }
    private void NextPage(object sender, RoutedEventArgs e) { page++; NavigationChanged(); Redraw(); }
    private void ToggleView(object sender, RoutedEventArgs e) => SetInspect(!Inspect.IsVisible);

    private void SetInspect(bool inspect)
    {
        if (inspect && Selected == null) return;
        NavigationChanged();
        Overview.Visibility = inspect ? Visibility.Hidden : Visibility.Visible;
        Inspect.Visibility = inspect ? Visibility.Visible : Visibility.Collapsed;
        LayoutChrome();
        Mode.Content = inspect ? "Overview  ·  Space" : "Inspect  ·  Space";
        OpenSelected();
        if (!inspect) Redraw();
    }

    private void QueueDetail()
    {
        detailTimer.Stop();
        if (currentPath != null) detailTimer.Start();
    }

    private PreviewArea PreviewBounds()
    {
        var dpi = VisualTreeHelper.GetDpi(Panes);
        // First pass before the cards exist. Their arranged image grids refine this estimate.
        double width = surface.Width > 0 ? surface.Width : Panes.ActualWidth / Panes.Columns;
        double height = surface.Height > 0 ? surface.Height : Math.Max(1, Panes.ActualHeight / Panes.Rows - 108);
        return new(width * dpi.DpiScaleX, height * dpi.DpiScaleY, zoom, Columns().Length);
    }

    private void ShowPath(TextureSet row, string path) => LoadPath(row, path, false);

    private async void LoadPath(TextureSet row, string path, bool detail)
    {
        if (detail)
        {
            previewJob?.Cancel();
            revision++;
        }
        else
        {
            bool linked = currentPath != null;
            ClearPreview();
            currentPath = path;
            PathLabel.Text = path;
            PathLabel.ToolTip = path;
            ShowMaps(row);
            if (!linked) { zoom = 1; offset = default; }
            TransformImages();
            surface = default;
            BeginGrid();
        }
        using var job = new CancellationTokenSource();
        previewJob = job;
        var token = job.Token;
        Status.Text = detail ? "Loading detail…" : "Loading linked previews…";
        try
        {
            // Let WPF arrange the new grid before sizing a decode in device pixels.
            await System.Windows.Threading.Dispatcher.Yield(System.Windows.Threading.DispatcherPriority.Loaded);
            token.ThrowIfCancellationRequested();
            var ids = Columns();
            var area = PreviewBounds();
            string baseRoot = root!;
            List<Preview> next = [];
            foreach (int id in ids)
            {
                var source = id == 0 ? null : sources[id - 1];
                if (source != null && !row.Sources.ContainsKey(id))
                {
                    next.Add(new(source.Provider, new(id, "missing"), null, "No provider for this set"));
                    continue;
                }
                await loader.WaitAsync(token);
                try
                {
                    var result = row.Results.GetValueOrDefault(id) ??
                        await Task.Run(() => row.Read(baseRoot, id, token), token);
                    token.ThrowIfCancellationRequested();
                    Accept(row, result);
                    var prior = detail ? visiblePreviews[next.Count] : null;
                    if (prior?.Image != null && prior.Provider.Id == id &&
                        prior.Sample.Sha256 == result.Hash(path) &&
                        !prior.NeedsDetail(area))
                    {
                        next.Add(prior);
                        continue;
                    }
                    var preview = await Task.Run(() => Preview.Load(path, baseRoot, source,
                        result.Maps.GetValueOrDefault(path)?.Size, token: token, area: area), token);
                    token.ThrowIfCancellationRequested();
                    if (preview.Sample.Sha256 != result.Hash(path)) row.Changed = true;
                    next.Add(preview);
                }
                finally { loader.Release(); }
            }
            token.ThrowIfCancellationRequested();
            visiblePreviews.Clear();
            visiblePreviews.AddRange(next);
            RenderCards();
            if (PreviewBounds() != area) QueueDetail();
            ScheduleStats();
        }
        catch (OperationCanceledException) when (job.IsCancellationRequested) { }
        catch (Exception) { if (!job.IsCancellationRequested) SelectionNotice("Preview failed · refresh to retry"); }
        finally { if (previewJob == job) previewJob = null; }
    }

    private static Brush ColorOf(string color) => (Brush)new BrushConverter().ConvertFromString(color)!;

    private static TextBlock Label(string text, string color, double size = 13) =>
        new() { Text = text, Foreground = ColorOf(color), FontSize = size, VerticalAlignment = VerticalAlignment.Center,
            TextTrimming = TextTrimming.CharacterEllipsis };

    private void Draw(Preview p, string? baseline)
    {
        bool current = p.Provider.Id == 0;
        string color = current ? "#75E3C2" : "#B9AEFF";
        var card = new DockPanel();
        var header = ProviderHeading(p.Provider.Id, Panes.Children.Count + 1);
        DockChild(card, header, Dock.Top);
        string comparison = baseline == null || p.Sample.Sha256 == null ? "Uncompared" :
            baseline == p.Sample.Sha256 ? "Identical" : "Different";
        var actions = Actions(p);
        DockPanel.SetDock(actions, Dock.Bottom);
        card.Children.Add(actions);
        var footer = new DockPanel { Margin = new(10, 4, 10, 4) };
        var hash = Label(current ? "Current" : comparison, "#9FACBF", 12);
        hash.ToolTip = p.Sample.Member == null ? p.Sample.Sha256 : $"{p.Sample.Member}\n{p.Sample.Sha256}";
        DockPanel.SetDock(hash, Dock.Right);
        footer.Children.Add(hash);
        var detail = Label(p.Image == null ? "Unavailable" : p.Detail, "#CBD5E3");
        detail.ToolTip = p.Detail;
        footer.Children.Add(detail);
        DockPanel.SetDock(footer, Dock.Bottom);
        card.Children.Add(footer);

        var area = new Grid { ClipToBounds = true, Background = ColorOf("#090D12") };
        if (p.Image != null)
        {
            var image = new Image { Source = p.Image, Stretch = Stretch.Uniform, RenderTransformOrigin = new(.5, .5) };
            if (images.Count == 0)
                area.SizeChanged += (_, e) => { surface = e.NewSize; QueueDetail(); };
            images.Add(image);
            area.Children.Add(image);
            area.Cursor = Cursors.Hand;
            area.MouseWheel += (_, e) => Zoom(e.Delta > 0 ? 1.2 : 1 / 1.2);
            area.MouseLeftButtonDown += (_, e) => { anchor = e.GetPosition(area); area.CaptureMouse(); };
            area.MouseMove += (_, e) =>
            {
                if (!area.IsMouseCaptured || anchor == null) return;
                var next = e.GetPosition(area);
                Pan(next - anchor.Value);
                anchor = next;
            };
            area.MouseLeftButtonUp += (_, _) => area.ReleaseMouseCapture();
        }
        else
        {
            var message = Label(p.Detail, "#FFC184", 14);
            message.TextWrapping = TextWrapping.Wrap;
            message.Margin = new(14);
            message.HorizontalAlignment = HorizontalAlignment.Center;
            area.Children.Add(message);
        }
        card.Children.Add(area);
        Panes.Children.Add(new Border { Child = card, CornerRadius = new(9), Margin = new(4),
            Background = ColorOf("#1B2532"), BorderBrush = ColorOf(CurrentPick(currentPath!)?.Identity == p.Provider.Identity ? "#75E3C2" : "#344053"), BorderThickness = new(1) });
    }

    private void Pan(Vector delta)
    {
        offset += delta;
        TransformImages();
    }

    private void Zoom(double factor)
    {
        zoom = Math.Clamp(zoom * factor, 1, 16);
        if (zoom == 1) offset = default;
        TransformImages();
        QueueDetail();
    }

    private void TransformImages()
    {
        Scale.Content = zoom == 1 ? "Fit" : $"{zoom:0.0}×";
        foreach (var image in images)
            image.RenderTransform = new MatrixTransform(zoom, 0, 0, zoom, offset.X, offset.Y);
    }

    private void ZoomIn(object sender, RoutedEventArgs e) => Zoom(1.2);
    private void ZoomOut(object sender, RoutedEventArgs e) => Zoom(1 / 1.2);
    private void Fit(object sender, RoutedEventArgs e) => Zoom(0);
}
