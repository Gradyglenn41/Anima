using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Microsoft.Win32;

namespace Anima.Viewer;

public partial class MainWindow : Window
{
    private record Item(string Key)
    {
        public string Name => Path.GetFileName(Key);
        public string Folder => Path.GetDirectoryName(Key) ?? "";
    }

    private string? root;
    private bool game;
    private readonly List<Candidate> inputs = [];
    private List<TextureSource> sources = [];
    private readonly List<Image> images = [];
    private double zoom = 1;
    private Vector offset;
    private Point? anchor;
    private int revision;
    private bool indexing;
    private readonly SemaphoreSlim loader = new(1);

    public MainWindow()
    {
        InitializeComponent();
        ClearPreview();
        Loaded += async (_, _) =>
        {
            if (Width > SystemParameters.WorkArea.Width || Height > SystemParameters.WorkArea.Height)
                WindowState = WindowState.Maximized;
            var args = Environment.GetCommandLineArgs();
            string? first = null;
            for (int i = 1; i < args.Length; i += 2)
            {
                if (i + 1 >= args.Length) { Status.Text = "Missing argument"; return; }
                string value = args[i + 1];
                switch (args[i])
                {
                    case "--base" or "--game-root" when root == null:
                        if (!SetRoot(value, args[i] == "--game-root")) return;
                        break;
                    case "--source": inputs.Add(new(value)); break;
                    case "--path" when i >= 3 && args[i - 2] == "--source":
                        inputs[^1] = inputs[^1] with { Relative = value };
                        break;
                    case "--only": first = value; break;
                    default: Status.Text = "Unknown or duplicate option"; return;
                }
            }
            if (root != null) await Index(first);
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
            if (review.HasWork && MessageBox.Show(this, "Changing the baseline clears session decisions. Continue?",
                "Change baseline", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
                return false;
            review = new();
        }
        root = next;
        game = isGame;
        RootLabel.Text = game ? "Game Data   /   Provider unknown" : $"Standalone   /   {ShortName(root)}";
        RootLabel.ToolTip = root;
        return true;
    }

    private static string ShortName(string path) => Path.GetFileName(Path.TrimEndingDirectorySeparator(path));

    private async void ChooseBase(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFolderDialog { Title = "Choose standalone asset root" };
        if (!indexing && dialog.ShowDialog(this) == true && SetRoot(dialog.FolderName, false))
            await Index();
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
                    (Files.SelectedItem as Item)?.Key ?? ShortName(path));
                if (target.Length == 0) continue;
            }
            additions.Add(new(path, target));
        }
        if (additions.Count > 0) await Index((Files.SelectedItem as Item)?.Key, additions);
    }

    private async void Refresh(object sender, RoutedEventArgs e) => await Index((Files.SelectedItem as Item)?.Key);

    private Item[] items = [];
    private int page;
    private string Warnings => sources.Any(s => s.Provider.Error != null)
        ? "Archive index failed · see source list     " : "";

    private async Task Index(string? first = null, List<Candidate>? additions = null)
    {
        if (root == null || indexing) return;
        indexing = true;
        int previousCount = sources.Count;
        StopScan();
        ClearPreview();
        Files.IsEnabled = Filter.IsEnabled = Search.IsEnabled = false;
        Status.Text = "Indexing candidates…";
        try
        {
            var indexed = await Task.Run(() =>
            {
                var providers = additions == null ? TextureSource.Index(inputs) :
                    sources.Concat(TextureSource.Index(additions, sources.Count)).ToList();
                var union = providers.SelectMany(s => s.Paths).Distinct().Order(StringComparer.Ordinal)
                    .Select(p => new Item(p)).ToArray();
                return (providers, union);
            });
            if (additions != null) inputs.AddRange(additions);
            sources = indexed.providers;
            items = indexed.union;
            Filter.ItemsSource = sources.Select(s => $"{s.Provider.Id:00}   " +
                (s.Provider.Error != null ? "Failed · " : "") + ShortName(s.Provider.Origin))
                .Prepend($"All sources   ·   {sources.Count}").ToArray();
            Filter.SelectedIndex = 0;
            Search.Clear();
            if (additions != null)
            {
                var added = sources.Skip(previousCount);
                if (first == null || !added.Any(s => s.Contains(first)))
                    first = added.SelectMany(s => s.Paths).Order(StringComparer.Ordinal).FirstOrDefault();
            }
            FilterPaths(first);
        }
        catch (Exception ex)
        {
            Status.Text = ex is ArgumentException ? ex.Message : "Source indexing failed";
            if (additions != null)
            {
                MessageBox.Show(this, Status.Text, "Cannot add source", MessageBoxButton.OK, MessageBoxImage.Warning);
                FilterPaths(first);
            }
            else
            {
                Files.ItemsSource = Filter.ItemsSource = null;
                items = [];
                sources = [];
                if (previousCount == 0) inputs.Clear();
                TitleLabel.Text = "Source unavailable";
                PathLabel.Text = "Check your sources and refresh";
                Count.Text = "TEXTURES     0";
            }
        }
        finally { indexing = false; Files.IsEnabled = Filter.IsEnabled = Search.IsEnabled = true; }
    }

    private CancellationTokenSource? scan;
    private HashSet<string>? changed;

    private void StopScan()
    {
        scan?.Cancel();
        scan = null;
        changed = null;
        Changes.IsChecked = false;
    }

    private async void ScanChanges(object sender, RoutedEventArgs e)
    {
        if (Changes.IsChecked != true || indexing || root == null)
        {
            StopScan();
            if (!indexing) FilterPaths();
            return;
        }
        using var job = new CancellationTokenSource();
        scan = job;
        var providers = SelectedSource == null ? sources : [SelectedSource];
        var keys = items;
        var baseline = root;
        Changes.Content = "Scanning… click to stop";
        try
        {
            var result = await Task.Run(() =>
            {
                HashSet<string> paths = [];
                foreach (var item in keys)
                {
                    job.Token.ThrowIfCancellationRequested();
                    try
                    {
                        string? hash = Inspector.ReadAt(baseline, item.Key).Sha256;
                        if (hash == null || providers.Any(s => s.Contains(item.Key) && s.Lookup(item.Key).Sha256 != hash))
                            paths.Add(item.Key);
                    }
                    catch (Exception ex) when (Bsa.ReadFailure(ex)) { paths.Add(item.Key); }
                }
                return paths;
            });
            if (job.IsCancellationRequested) return;
            changed = result;
            FilterPaths();
        }
        catch (OperationCanceledException) { }
        catch (Exception) { if (scan == job) { StopScan(); Status.Text = "Hash scan failed"; } }
        finally
        {
            if (scan == job) scan = null;
            if (scan == null) Changes.Content = "Changes & unknowns";
        }
    }

    private void ChangeFilter(object sender, SelectionChangedEventArgs e)
    {
        if (!indexing) { StopScan(); FilterPaths(); }
    }

    private void SearchPaths(object sender, TextChangedEventArgs e)
    {
        if (!indexing) FilterPaths();
    }

    private TextureSource? SelectedSource => Filter.SelectedIndex > 0 ? sources[Filter.SelectedIndex - 1] : null;

    private void FilterPaths(string? first = null)
    {
        ClearPreview();
        var source = SelectedSource;
        var search = Search.Text.Trim().Replace('/', '\\');
        var visible = items.Where(i => (changed == null || changed.Contains(i.Key)) && (source == null || source.Contains(i.Key)) &&
            i.Key.Contains(search, StringComparison.OrdinalIgnoreCase)).ToArray();
        Count.Text = $"TEXTURES     {visible.Length:N0}";
        // WPF can retain an equal selection across a refresh without raising
        // SelectionChanged. Always reopen the bytes for the target row.
        Files.SelectedItem = null;
        Files.ItemsSource = visible;
        var target = first == null ? visible.FirstOrDefault() :
            visible.FirstOrDefault(i => i.Key.Equals(first.Replace('/', '\\'), StringComparison.OrdinalIgnoreCase));
        if (target == null)
        {
            TitleLabel.Text = sources.Count == 0 ? "Compare textures" : "No matching candidate path";
            PathLabel.Text = first ?? search;
            Status.Text = Warnings + (sources.Count == 0 ? "Drop folders, DDS files or SSE BSAs" : "Select another texture or change filters");
        }
        else
        {
            Files.SelectedItem = target;
            Files.ScrollIntoView(target);
        }
    }

    private void ClearPreview()
    {
        revision++;
        Maps.Children.Clear();
        currentPath = null;
        visiblePreviews.Clear();
        UpdateDecision();
        Panes.Children.Clear();
        images.Clear();
        Page.Text = "";
        Previous.IsEnabled = Next.IsEnabled = false;
    }

    private async void Navigate(object sender, SelectionChangedEventArgs e)
    {
        page = 0;
        if (Files.SelectedItem is Item item) await ShowPath(item.Key);
    }

    private async void Redisplay(object sender, RoutedEventArgs e)
    {
        if (!indexing && Files.SelectedItem is Item item) await ShowPath(item.Key);
    }

    private void PreviousPage(object sender, RoutedEventArgs e) { page--; Redisplay(sender, e); }
    private void NextPage(object sender, RoutedEventArgs e) { page++; Redisplay(sender, e); }

    private async Task ShowPath(string path)
    {
        ClearPreview();
        int ticket = revision;
        currentPath = path;
        ShowMaps(path);
        TitleLabel.Text = Path.GetFileName(path);
        int absent = sources.Count(s => !s.Contains(path) && s.Provider.Error == null);
        PathLabel.Text = path + (absent == 0 ? "" : $"    ·    Missing in {absent}");
        PathLabel.ToolTip = path;
        zoom = 1;
        offset = default;
        Scale.Content = "Fit";
        Status.Text = "Loading previews…";
        var alternatives = sources.Where(s => s.Contains(path) && (SelectedSource == null || SelectedSource == s)).ToArray();
        int pages = Math.Max(1, (alternatives.Length + 1) / 2);
        page = Math.Clamp(page, 0, pages - 1);
        Previous.IsEnabled = page > 0;
        Next.IsEnabled = page + 1 < pages;
        Page.Text = $"{page + 1} / {pages}";
        var selected = alternatives.Skip(2 * page).Take(2).Cast<TextureSource?>().Prepend(null);
        string baseRoot = root!;
        foreach (var source in selected)
        {
            await loader.WaitAsync();
            try
            {
                if (ticket != revision) return;
                var preview = await Task.Run(() => Preview.Load(path, baseRoot, source));
                if (ticket != revision) return;
                visiblePreviews.Add(preview);
            }
            catch (Exception) { if (ticket == revision) Status.Text = "Preview failed"; return; }
            finally { loader.Release(); }
        }
        RenderCards();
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
        var header = new StackPanel { Margin = new(15, 12, 15, 12) };
        string comparison = baseline == null || p.Sample.Sha256 == null ? "Uncompared" :
            baseline == p.Sample.Sha256 ? "Identical" : "Different";
        header.Children.Add(Label(current ? "BASELINE" : $"ALTERNATIVE   {p.Provider.Id:00}    /    {p.Provider.Kind.ToUpperInvariant()}    ·    {comparison}", color, 11));
        var title = Label(current && game ? "Game Data · unknown provider" : ShortName(p.Provider.Origin), "#F0F3FA", 17);
        title.FontWeight = FontWeights.SemiBold;
        title.ToolTip = p.Sample.Member == null ? p.Provider.Origin : $"{p.Provider.Origin}\n{p.Sample.Member}";
        header.Children.Add(title);
        if (p.Provider.Parent is int parent && sources[parent - 1].Contains(currentPath!))
            title.ToolTip += $"\nLoose path also indexed in source {parent:00}.";
        DockPanel.SetDock(header, Dock.Top);
        card.Children.Add(header);
        var actions = Actions(p);
        DockPanel.SetDock(actions, Dock.Bottom);
        card.Children.Add(actions);
        var footer = new DockPanel { Margin = new(14, 11, 14, 11) };
        var hash = Label(p.Sample.Sha256?[..12] ?? "", "#9FACBF", 12);
        hash.ToolTip = p.Sample.Sha256;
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
            images.Add(image);
            area.Children.Add(image);
            area.Cursor = Cursors.Hand;
            area.MouseWheel += (_, e) => Zoom(e.Delta > 0 ? 1.2 : 1 / 1.2);
            area.MouseLeftButtonDown += (_, e) => { anchor = e.GetPosition(area); area.CaptureMouse(); };
            area.MouseMove += (_, e) =>
            {
                if (!area.IsMouseCaptured || anchor == null) return;
                var next = e.GetPosition(area);
                offset += next - anchor.Value;
                anchor = next;
                TransformImages();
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
        Panes.Children.Add(new Border { Child = card, CornerRadius = new(9), Margin = new(5, 0, 5, 0),
            Background = ColorOf("#1B2532"), BorderBrush = ColorOf(review.Get(currentPath!)?.Source?.Origin == p.Provider.Origin ? "#75E3C2" : "#344053"), BorderThickness = new(1) });
    }

    private void Zoom(double factor)
    {
        zoom = Math.Clamp(zoom * factor, 1, 16);
        if (zoom == 1) offset = default;
        TransformImages();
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
