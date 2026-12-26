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
                    case "--only": first = value; break;
                    default: Status.Text = "Unknown or duplicate option"; return;
                }
            }
            if (root != null) await Index(first);
        };
    }

    private bool SetRoot(string path, bool isGame)
    {
        try { root = Inspector.Root(path, isGame); }
        catch (Exception) { Status.Text = "Cannot open this root. Check the path and permissions."; return false; }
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
        if (!indexing && dialog.ShowDialog(this) == true) await Add(dialog.FolderName);
    }

    private async void DropFiles(object sender, DragEventArgs e)
    {
        if (!indexing && e.Data.GetData(DataFormats.FileDrop) is string[] files && files.Length > 0)
            await Add(files[0]);
    }

    private async Task Add(string path)
    {
        if (root == null) { Status.Text = "Choose a base first"; return; }
        inputs.Clear();
        inputs.Add(new(path));
        await Index();
    }

    private async void Refresh(object sender, RoutedEventArgs e) => await Index((Files.SelectedItem as Item)?.Key);

    private async Task Index(string? first = null)
    {
        if (root == null || indexing) return;
        indexing = true;
        revision++;
        Panes.Children.Clear();
        Files.ItemsSource = null;
        Status.Text = "Indexing candidates…";
        try
        {
            var indexed = await Task.Run(() =>
            {
                var providers = TextureSource.Index(inputs);
                var items = providers.SelectMany(s => s.Paths).Distinct().Order(StringComparer.Ordinal)
                    .Select(p => new Item(p)).ToArray();
                return (providers, items);
            });
            sources = indexed.providers;
            Count.Text = $"TEXTURES     {indexed.items.Length:N0}";
            Files.ItemsSource = indexed.items;
            var target = first == null ? indexed.items.FirstOrDefault() :
                indexed.items.FirstOrDefault(i => i.Key.Equals(first.Replace('/', '\\'), StringComparison.OrdinalIgnoreCase));
            if (target == null)
                Status.Text = sources.Count == 0 ? "Drop a candidate folder" : "No matching candidate textures";
            else
            {
                Files.SelectedItem = target;
                Files.ScrollIntoView(target);
            }
        }
        catch (Exception ex) { Status.Text = ex is ArgumentException ? ex.Message : "Source indexing failed"; }
        finally { indexing = false; }
    }

    private async void Navigate(object sender, SelectionChangedEventArgs e)
    {
        if (Files.SelectedItem is Item item) await ShowPath(item.Key);
    }

    private async Task ShowPath(string path)
    {
        int ticket = ++revision;
        TitleLabel.Text = Path.GetFileName(path);
        PathLabel.Text = path;
        Panes.Children.Clear();
        images.Clear();
        zoom = 1;
        offset = default;
        Scale.Content = "Fit";
        Status.Text = "Loading previews…";
        var selected = sources.Take(1).Cast<TextureSource?>().Prepend(null).ToArray();
        foreach (var source in selected)
        {
            await loader.WaitAsync();
            try
            {
                if (ticket != revision) return;
                var preview = await Task.Run(() => Preview.Load(path, root!, source));
                if (ticket != revision) return;
                Draw(preview);
            }
            catch (Exception) { if (ticket == revision) Status.Text = "Preview failed"; return; }
            finally { loader.Release(); }
        }
        Status.Text = "Scroll to zoom    ·    Drag to pan    ·    Click the zoom value to fit";
    }

    private static Brush ColorOf(string color) => (Brush)new BrushConverter().ConvertFromString(color)!;

    private static TextBlock Label(string text, string color, double size = 13) =>
        new() { Text = text, Foreground = ColorOf(color), FontSize = size, VerticalAlignment = VerticalAlignment.Center,
            TextTrimming = TextTrimming.CharacterEllipsis };

    private void Draw(Preview p)
    {
        bool current = p.Provider.Id == 0;
        string color = current ? "#75E3C2" : "#B9AEFF";
        var card = new DockPanel();
        var header = new StackPanel { Margin = new(15, 12, 15, 12) };
        header.Children.Add(Label(current ? "BASELINE" : $"ALTERNATIVE   {p.Provider.Id:00}", color, 11));
        var title = Label(current && game ? "Game Data · unknown provider" : ShortName(p.Provider.Origin), "#F0F3FA", 17);
        title.FontWeight = FontWeights.SemiBold;
        title.ToolTip = p.Provider.Origin;
        header.Children.Add(title);
        DockPanel.SetDock(header, Dock.Top);
        card.Children.Add(header);
        var footer = new DockPanel { Margin = new(14, 11, 14, 11) };
        var hash = Label(p.Sample.Sha256?[..12] ?? "", "#9FACBF", 12);
        hash.ToolTip = p.Sample.Sha256;
        DockPanel.SetDock(hash, Dock.Right);
        footer.Children.Add(hash);
        footer.Children.Add(Label(p.Image == null ? "Unavailable" : p.Detail, "#CBD5E3"));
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
            message.HorizontalAlignment = HorizontalAlignment.Center;
            area.Children.Add(message);
        }
        card.Children.Add(area);
        Panes.Children.Add(new Border { Child = card, CornerRadius = new(9), Margin = new(5, 0, 5, 0),
            Background = ColorOf("#1B2532"), BorderBrush = ColorOf("#344053"), BorderThickness = new(1) });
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
