using System.IO;
using System.Windows;
using System.Windows.Controls;

namespace Anima.Viewer;

public partial class MainWindow
{
    private Review review = new();
    private string? currentPath;
    private readonly List<Preview> visiblePreviews = [];
    private readonly Dictionary<int, string> verified = [];

    private static Button ActionButton(string text, Action run, bool enabled = true)
    {
        var button = new Button { Content = text, IsEnabled = enabled, Padding = new(10, 6, 10, 6) };
        button.Click += (_, _) => run();
        return button;
    }

    private void ShowMaps(string path)
    {
        verified.Clear();
        string stem = TextureSource.Stem(path);
        foreach (string suffix in new[] { "", "_n", "_msn", "_s", "_sk", "_g", "_m", "_p", "_h" })
        {
            string key = stem + suffix + ".dds";
            if (!sources.Any(s => s.Contains(key) && (SelectedSource == null || s == SelectedSource))) continue;
            var button = ActionButton(TextureSource.MapRole(key), () =>
            {
                indexing = true;
                Search.Clear();
                StopScan();
                indexing = false;
                FilterPaths(key);
            });
            if (key == path) button.Style = (Style)FindResource("Primary");
            button.ToolTip = key;
            Maps.Children.Add(button);
        }
    }

    private void RenderCards()
    {
        if (currentPath == null || visiblePreviews.Count == 0) return;
        Panes.Children.Clear();
        images.Clear();
        string? baseline = visiblePreviews[0].Sample.Sha256;
        int hidden = 0;
        foreach (var preview in visiblePreviews)
        {
            if (preview.Provider.Id != 0 &&
                ((HideSame.IsChecked == true && baseline != null && baseline == preview.Sample.Sha256) ||
                 (HideRejected.IsChecked == true && review.Excluded(currentPath, preview.Provider))))
            {
                hidden++;
                continue;
            }
            Draw(preview, baseline);
        }
        TransformImages();
        UpdateDecision();
        Status.Text = Warnings + (hidden > 0 ? $"{hidden} hidden on this page" :
            "Scroll to zoom    ·    Drag to pan    ·    Click the zoom value to fit");
    }

    private void UpdateDecision()
    {
        var choice = currentPath == null ? null : review.Get(currentPath);
        bool unlocked = currentPath != null && choice?.Locked != true;
        Defer.IsEnabled = unlocked && visiblePreviews.Count > 0;
        Clear.IsEnabled = unlocked && choice != null;
        Lock.IsEnabled = choice != null;
        Lock.Content = unlocked || choice == null ? "Lock" : "Unlock";
        string text = currentPath == null ? "" : choice?.Action ?? "Undecided";
        bool warning = false;
        if (choice?.Source is Provider source)
        {
            text += $"   ·   {ShortName(source.Origin)}";
            var preview = visiblePreviews.FirstOrDefault(p => p.Provider.Origin == source.Origin && p.Provider.Kind == source.Kind);
            if (choice.Pending) text += "   ·   Pending review";
            else if (preview != null && !Review.Matches(choice, preview.Provider, preview.Sample))
            {
                text += "   ·   Changed or unavailable — review again";
                warning = true;
            }
            else if (visiblePreviews.Count != 0 && choice.BaselineHash != visiblePreviews[0].Sample.Sha256)
            {
                text += "   ·   Baseline changed — review again";
                warning = true;
            }
            else if (preview == null) text += "   ·   Source outside view or missing";
        }
        if (choice?.Locked == true) text += "   ·   Locked";
        DecisionLabel.Text = text;
        DecisionLabel.ToolTip = text;
        DecisionLabel.Foreground = ColorOf(warning ? "#FFC184" : choice == null ? "#A3B0C4" : "#75E3C2");
        Progress.Text = $"{review.ReviewedCount:N0} reviewed   /   {items.Length:N0} paths";
    }

    private void SetChoice(Decision? decision)
    {
        if (currentPath == null) return;
        if (decision?.Reviewed != null)
            decision = decision with { BaselineHash = visiblePreviews[0].Sample.Sha256 };
        review.Choose(currentPath, decision);
        RenderCards();
    }

    private void DeferPath(object sender, RoutedEventArgs e) => SetChoice(new("Deferred"));
    private void ClearPath(object sender, RoutedEventArgs e) => SetChoice(null);
    private void LockPath(object sender, RoutedEventArgs e)
    {
        if (currentPath == null) return;
        review.ToggleLock(currentPath);
        RenderCards();
    }

    private Panel Actions(Preview preview)
    {
        string path = currentPath!;
        Provider provider = preview.Provider;
        var choice = review.Get(path);
        bool current = provider.Id == 0;
        bool excluded = review.Excluded(path, provider);
        bool unlocked = choice?.Locked != true;
        var controls = new StackPanel { Margin = new(10, 0, 10, 10) };
        var row = new WrapPanel();
        var select = ActionButton(current ? "Keep current" : "Select",
            () => SetChoice(new(current ? "Kept" : "Selected", provider, preview.Sample)),
            unlocked && preview.Image != null && !excluded);
        if (choice?.Source?.Origin == provider.Origin) select.Style = (Style)FindResource("Primary");
        row.Children.Add(select);
        if (current)
        {
            var note = Label("   Loose baseline   ·   RGB preview", "#A3B0C4", 12);
            controls.Children.Add(note);
        }
        else
        {
            var source = sources[provider.Id - 1];
            string state = verified.GetValueOrDefault(provider.Id) ?? source.Companion(path);
            string companion = TextureSource.MapRole(path) == "base" ? "Normal" : "Base";
            var check = new DockPanel { Margin = new(3, 0, 3, 6) };
            if (state == "unchecked" && provider.Kind != "dds")
            {
                var button = ActionButton("Check", () => CheckMap(source, path));
                button.Padding = new(7, 2, 7, 2);
                DockPanel.SetDock(button, Dock.Right);
                check.Children.Add(button);
            }
            var status = Label($"{companion}  ·  {state}", state switch
            {
                "verified" => "#75E3C2", "unchecked" => "#A3B0C4", _ => "#FFC184"
            }, 12);
            status.ToolTip = provider.Kind == "dds" ? "Only this DDS was mapped." :
                "Checks readability in this source only. Inspect each map before choosing it.";
            check.Children.Add(status);
            controls.Children.Add(check);
            row.Children.Add(ActionButton(excluded ? "Restore" : "Exclude", () =>
            {
                review.ToggleExclusion(path, provider);
                RenderCards();
            }, unlocked && choice?.Source?.Origin != provider.Origin));
            row.Children.Add(ActionButton("Defaults…", () => Defaults(source, path)));
        }
        controls.Children.Add(row);
        return controls;
    }

    private async void CheckMap(TextureSource source, string path)
    {
        int ticket = revision;
        verified[source.Provider.Id] = "checking…";
        RenderCards();
        string state;
        try { state = await Task.Run(() => source.Companion(path, verify: true)); }
        catch (Exception) { state = "unreadable"; }
        if (ticket != revision) return;
        verified[source.Provider.Id] = state;
        RenderCards();
    }

    private void Defaults(TextureSource source, string path)
    {
        string folder = Path.GetDirectoryName(path) ?? "";
        string[] parts = path.Split('\\');
        string category = string.Join('\\', parts.Take(Math.Min(parts.Length - 1, parts[0] == "textures" ? 2 : 1)));
        var window = new Window
        {
            Owner = this, Width = 620, Height = 490, WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Title = $"Preview defaults · {ShortName(source.Provider.Origin)}",
            Background = Background, Foreground = Foreground
        };
        var body = new DockPanel { Margin = new(18) };
        var scope = new ComboBox
        {
            ItemsSource = new[] { $"Folder only · {folder}", $"Category · {category}", "Whole provider" },
            SelectedIndex = 0
        };
        var summary = Label("", "#75E3C2");
        summary.Margin = new(0, 12, 0, 12);
        var paths = new ListBox();
        string[] eligible = [];
        var apply = ActionButton("Apply pending defaults", () =>
        {
            review.Apply(eligible, source.Provider);
            window.Close();
            RenderCards();
        });
        apply.Margin = new(0, 12, 0, 0);
        void RefreshList()
        {
            var all = source.Paths.Where(p => scope.SelectedIndex switch
            {
                0 => Path.GetDirectoryName(p) == folder,
                1 => category.Length == 0 ? Path.GetDirectoryName(p) == "" : p.StartsWith(category + "\\", StringComparison.Ordinal),
                _ => true
            }).ToArray();
            eligible = all.Where(p => review.Eligible(p, source.Provider)).Order(StringComparer.Ordinal).ToArray();
            summary.Text = $"{eligible.Length:N0} pending   ·   {all.Length - eligible.Length:N0} protected   ·   Each map still needs review";
            apply.IsEnabled = eligible.Length > 0;
            paths.ItemsSource = eligible;
        }
        scope.SelectionChanged += (_, _) => RefreshList();
        RefreshList();
        DockPanel.SetDock(scope, Dock.Top);
        DockPanel.SetDock(summary, Dock.Top);
        DockPanel.SetDock(apply, Dock.Bottom);
        body.Children.Add(scope);
        body.Children.Add(summary);
        body.Children.Add(apply);
        body.Children.Add(paths);
        window.Content = body;
        window.ShowDialog();
    }
}
