using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Anima.Viewer;

public partial class MainWindow
{
    private Review review = new();
    private string? currentPath;
    private readonly List<Preview> visiblePreviews = [];
    private bool choosing;

    private static Button ActionButton(string text, Action run, bool enabled = true)
    {
        var button = new Button { Content = text, IsEnabled = enabled, Padding = new(10, 6, 10, 6) };
        button.Click += (_, _) => run();
        return button;
    }

    private void Shortcut(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.F11 || fullscreen && e.Key == Key.Escape)
        {
            if (!e.IsRepeat) Fullscreen(!fullscreen);
            e.Handled = true;
            return;
        }
        if (ProjectShortcut(e)) return;
        if (indexing || choosing || Keyboard.FocusedElement is TextBox or ComboBox || e.IsRepeat && e.Key is not (Key.Up or Key.Down)) return;
        if (Keyboard.Modifiers == ModifierKeys.Control && e.Key is Key.Z or Key.Y)
            History(e.Key == Key.Y);
        else if (Keyboard.Modifiers != ModifierKeys.None || Selected is not TextureSet row) return;
        else if (e.Key == Key.Space) SetInspect(!Inspect.IsVisible);
        else if (e.Key == Key.D) DeferPath(this, e);
        else if (e.Key is Key.Up or Key.Down)
        {
            Files.SelectedIndex = Math.Clamp(Files.SelectedIndex + (e.Key == Key.Up ? -1 : 1), 0, Files.Items.Count - 1);
            Files.ScrollIntoView(Selected);
        }
        else if (e.Key is >= Key.D1 and <= Key.D6)
        {
            var columns = Columns();
            int index = e.Key - Key.D1;
            if (index < columns.Length && (!Inspect.IsVisible || Panes.Children.Count == columns.Length))
                SelectBundle(row, columns[index]);
        }
        else return;
        e.Handled = true;
    }

    private string Summary(TextureSet row)
    {
        var d = review.Get(row.Key);
        List<string> parts = [];
        if (row.Results.TryGetValue(0, out var live) && row.MasksCurrent(live, null))
            parts.Add("Previous output matches");
        if (row.Checking) parts.Add("Verifying…");
        if (otherGame || game && row.Results.TryGetValue(0, out var baseline) && baseline.Hash(row.Base) == null)
            parts.Add("Baseline unresolved");
        if (Stale(row)) parts.Add("Changed · review again");
        if (IsNew(row)) parts.Add("New alternative");
        if (d != null)
        {
            parts.Add(d.Action + (d.Source == null ? "" : " · " + ShortName(d.Source.Origin)));
            if (d.Exceptions.Count > 0) parts.Add($"{d.Exceptions.Count} map override(s)");
            if (d.Action != "Deferred" && d.SelectionWarning is string warning)
                parts.Add(warning == "Pending" ? warning : $"Pending · {warning}");
            if (d.Locked) parts.Add("Locked");
        }
        if (parts.Count == 0) parts.Add(row.Results.Count == 0 ? "Unchecked" : Identical(row) ? "Identical set" : "Undecided");
        return string.Join("    ·    ", parts);
    }

    private void UpdateDecision()
    {
        var row = Selected;
        var d = row == null ? null : review.Get(row.Key);
        bool unlocked = d?.Locked != true;
        Lock.Content = unlocked ? "Lock" : "Unlock";
        Lock.IsEnabled = d != null;
        Defer.IsEnabled = row != null && unlocked;
        Clear.IsEnabled = d != null && unlocked;
        Mode.IsEnabled = row != null;
        DecisionLabel.Text = row == null ? "" : Summary(row);
        DecisionLabel.ToolTip = d == null ? null : string.Join("\n", d.Included().Select(pair =>
            $"{pair.Key} · {pair.Value.Source?.Origin}\n{pair.Value.Reviewed?.Member} {pair.Value.Reviewed?.Sha256}"));
        DecisionLabel.Foreground = ColorOf(row != null && Stale(row) ? "#FFBF81" : "#75E3C2");
    }

    private async void SelectBundle(TextureSet row, int id, string? path = null, Preview? map = null)
    {
        if (choosing || indexing || root == null) return;
        if (review.Get(row.Key)?.Locked == true) { SelectionNotice("Unlock this set before choosing"); return; }
        if (scan != null) { SelectionNotice("Wait for the scan or cancel it before selecting"); return; }
        if (id != 0 && !row.Sources.ContainsKey(id)) { SelectionNotice("No provider in this column"); return; }
        Files.SelectedItem = row;
        if (!row.Results.TryGetValue(id, out var seen) || !row.Results.TryGetValue(0, out var before))
        {
            SelectionNotice("Wait for the preview before choosing");
            return;
        }
        if (review.Excluded(row.Key, seen.Source)) { SelectionNotice("Restore the excluded provider before choosing"); return; }
        if (path == null ? !seen.Included.Any() : map?.Image == null || currentPath != path)
        {
            SelectionNotice("Unavailable · refresh or choose a readable provider");
            return;
        }
        var prior = review.Get(row.Key);
        choosing = true;
        int ticket = revision;
        string baseRoot = root;
        try
        {
            var checkedPair = await Task.Run(() => row.Recheck(baseRoot, before, seen, path, map?.Sample));
            if (ticket != revision || Selected != row || scan != null || review.Get(row.Key) != prior) return;
            if (checkedPair == null)
            {
                row.Changed = true;
                Changed(row);
                SelectionNotice("Source changed since preview · refresh and review");
                return;
            }
            var (current, pick) = checkedPair.Value;
            if (id == 0 && row.MasksCurrent(current, path))
            {
                SelectionNotice("Choice unchanged · disable previous output and refresh before choosing Current");
                return;
            }
            if (path != null)
            {
                review.Override(row.Key, path, new("Exception", pick.Source, pick.Maps[path],
                    BaselineHash: current.Hash(path)));
                Changed(row);
                return;
            }
            if (pick.PreviewPath == null || pick.Hash(pick.PreviewPath) is not string hash ||
                !thumbnails.ContainsKey(hash) && !visiblePreviews.Any(p => p.Image != null && p.Sample.Sha256 == hash))
            {
                SelectionNotice("Open a readable preview before choosing");
                return;
            }
            review.Pick(row.Key, pick, current, generation);
            row.Changed = false;
            previous.Remove(row.Key);
            Changed(row, advance: true);
        }
        catch (Exception) { SelectionNotice("Could not verify selection · refresh"); }
        finally { choosing = false; }
    }

    private void Changed(TextureSet row, bool advance = false)
    {
        SelectionNotice("");
        if (advance && Auto.IsChecked == true && Selected == row)
        {
            int index = Files.SelectedIndex;
            var next = Files.Items.Cast<TextureSet>().Skip(index + 1).FirstOrDefault(Matches);
            FilterPaths(next?.Key);
            return;
        }
        UpdateCounts();
        RefreshStats(Files.Items.Count);
        UpdateDecision();
        foreach (var grid in realized.Where(g => g.DataContext == row).ToArray()) Populate(grid);
        if (Inspect.IsVisible && Selected == row) RenderCards();
    }

    private void History(bool forward)
    {
        string? key = review.Move(forward);
        if (key != null) FilterPaths(key);
    }
    private void Undo(object sender, RoutedEventArgs e) => History(false);
    private void Redo(object sender, RoutedEventArgs e) => History(true);
    private void DeferPath(object sender, RoutedEventArgs e)
    {
        if (Selected is not TextureSet row || review.Get(row.Key)?.Locked == true) return;
        review.Defer(row.Key, generation);
        Changed(row, true);
    }
    private void ClearPath(object sender, RoutedEventArgs e)
    {
        if (Selected is not TextureSet row) return;
        review.Choose(row.Key, null);
        Changed(row);
    }
    private void LockPath(object sender, RoutedEventArgs e)
    {
        if (Selected is not TextureSet row) return;
        review.ToggleLock(row.Key);
        Changed(row);
    }

    private Provider? CurrentPick(string path) => Selected == null ? null :
        review.Get(Selected.Key)?.Included().GetValueOrDefault(path)?.Source;

    private void ShowMapControls(object sender, RoutedEventArgs e)
    {
        if (Selected == null) return;
        ShowMaps(Selected);
        RenderCards();
    }

    private void ShowMaps(TextureSet row)
    {
        Maps.Children.Clear();
        if (ShowDetails.IsChecked != true) return;
        foreach (string path in row.Paths)
        {
            if (!row.Sources.Values.Any(s => s.Contains(path)) &&
                !(row.Results.GetValueOrDefault(0)?.Maps.ContainsKey(path) ?? false)) continue;
            string name = TextureSource.MapRole(path);
            if (CurrentPick(path) is Provider chosen)
                name += $"  ·  {(chosen.Id == 0 ? "Current" : ShortName(chosen.Origin))}";
            var map = ActionButton(name, () => { NavigationChanged(); ShowPath(row, path); });
            if (path == currentPath) map.Style = (Style)FindResource("Primary");
            map.ToolTip = path;
            Maps.Children.Add(map);
        }
        if (currentPath != null && review.Get(row.Key)?.Exceptions.ContainsKey(currentPath) == true)
            Maps.Children.Add(ActionButton("Remove exception", () =>
            {
                review.Override(row.Key, currentPath, null);
                Changed(row);
            }));
    }

    private void RenderCards()
    {
        if (currentPath == null || Selected is not TextureSet row) return;
        ShowMaps(row);
        Panes.Children.Clear();
        images.Clear();
        BeginGrid();
        var shown = new List<Bundle>();
        foreach (var preview in visiblePreviews)
        {
            if (!row.Results.TryGetValue(preview.Provider.Id, out var data))
            {
                Placeholder(preview.Provider.Id, "No provider for this set");
                continue;
            }
            if (HideRejected.IsChecked == true && review.Excluded(row.Key, data.Source))
            {
                Placeholder(preview.Provider.Id, "Excluded");
                continue;
            }
            if (HideSame.IsChecked == true && shown.Any(data.Duplicate))
            {
                Placeholder(preview.Provider.Id, "Duplicate · expand in sidebar");
                continue;
            }
            shown.Add(data);
            Draw(preview, row.Results[0].Hash(currentPath));
        }
        TransformImages();
        UpdateDecision();
        Status.Text = "Wheel to zoom   ·   Drag to pan   ·   Maps for exceptions   ·   Turn off duplicate collapse to see every provider";
    }

    private Panel Actions(Preview preview)
    {
        var row = Selected!;
        var path = currentPath!;
        var provider = preview.Provider;
        int id = provider.Id;
        var data = row.Results[id];
        bool excluded = review.Excluded(row.Key, provider);
        bool unlocked = review.Get(row.Key)?.Locked != true;
        var controls = new StackPanel { Margin = new(8, 0, 8, 6) };
        string note = data.Warning ?? (row.NormalDiffers(data) ? "Normal differs" : $"{data.Maps.Count} maps verified");
        var status = Label(note, data.Warning == null ? "#75E3C2" : "#FFC184");
        status.ToolTip = Describe(row, data);
        controls.Children.Add(status);
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, Margin = new(0, 3, 0, 0) };
        var select = ActionButton(id == 0 ? "Keep set" : "Select set", () => SelectBundle(row, id),
            unlocked && !excluded && data.Included.Any());
        if (review.Get(row.Key) is { Pending: false } d && d.Source?.Identity == provider.Identity) select.Style = (Style)FindResource("Primary");
        buttons.Children.Add(select);
        if (ShowDetails.IsChecked == true)
        {
            var exception = ActionButton("Use map", () => SelectBundle(row, id, path, preview),
                unlocked && !excluded && preview.Image != null && preview.Sample.Sha256 == data.Hash(path));
            if (CurrentPick(path)?.Identity == provider.Identity) exception.Style = (Style)FindResource("Primary");
            buttons.Children.Add(exception);
        }
        if (id != 0)
        {
            buttons.Children.Add(ActionButton(excluded ? "Restore" : "Exclude", () =>
            {
                review.ToggleExclusion(row.Key, provider);
                Changed(row);
            }, unlocked && review.Get(row.Key)?.Source?.Identity != provider.Identity));
            buttons.Children.Add(ActionButton("Defaults…", () => Defaults(row.Sources[id], row.Key)));
        }
        foreach (Button button in buttons.Children) button.Padding = new(6, 4, 6, 4);
        controls.Children.Add(new Viewbox { StretchDirection = StretchDirection.DownOnly,
            HorizontalAlignment = HorizontalAlignment.Left, Child = buttons });
        return controls;
    }

    private void Defaults(TextureSource source, string path)
    {
        string folder = Path.GetDirectoryName(path) ?? "";
        string category = Selected!.Category;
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
            review.Apply(eligible, source.Provider, (string)scope.SelectedItem);
            window.Close();
            FilterPaths(path);
            Status.Text = "Pending only · choose Review batch to inspect and approve";
        });
        apply.Margin = new(0, 12, 0, 0);
        void RefreshList()
        {
            var all = items.Where(r => r.Sources.ContainsKey(source.Provider.Id) && (scope.SelectedIndex switch
            {
                0 => r.Folder == folder,
                1 => r.Category == category,
                _ => true
            })).Select(r => r.Key).ToArray();
            eligible = all.Where(p => review.CanPropose(p, source.Provider, (string)scope.SelectedItem)).Order(StringComparer.Ordinal).ToArray();
            summary.Text = $"{eligible.Length:N0} pending   ·   {all.Length - eligible.Length:N0} protected   ·   Review batch to approve";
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
