using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Anima.Viewer;

public partial class MainWindow
{
    // Never retain a full-size decoder buffer in the thumbnail cache.
    private readonly Dictionary<string, BitmapSource> thumbnails = [];
    private readonly SemaphoreSlim workers = new(2);
    private readonly HashSet<Grid> realized = [];

    private static BitmapSource Shrink(BitmapSource image)
    {
        double ratio = Math.Min(1, 216d / Math.Max(image.PixelWidth, image.PixelHeight));
        BitmapSource small = ratio == 1 ? image : new TransformedBitmap(image, new ScaleTransform(ratio, ratio));
        int stride = (small.PixelWidth * small.Format.BitsPerPixel + 7) / 8;
        byte[] pixels = new byte[stride * small.PixelHeight];
        small.CopyPixels(pixels, stride, 0);
        var copy = BitmapSource.Create(small.PixelWidth, small.PixelHeight, 96, 96, small.Format, null, pixels, stride);
        copy.Freeze();
        return copy;
    }

    private void RowLoaded(object sender, RoutedEventArgs e)
    {
        var grid = (Grid)sender;
        realized.Add(grid);
        Populate(grid);
    }

    private void RowChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (sender is Grid grid && realized.Contains(grid)) Populate(grid);
    }

    private void RowGone(object sender, RoutedEventArgs e)
    {
        var grid = (Grid)sender;
        realized.Remove(grid);
        ResetGrid(grid);
    }

    private static void ResetGrid(Grid grid)
    {
        (grid.Tag as CancellationTokenSource)?.Cancel();
        grid.Tag = null;
        grid.Children.Clear();
    }

    private void RowClick(object sender, MouseButtonEventArgs e)
    {
        if (e.ClickCount == 2 && sender is Grid { DataContext: TextureSet row })
        {
            Files.SelectedItem = row;
            SetInspect(true);
            e.Handled = true;
        }
    }

    private void ResizeTiles(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (IsLoaded) foreach (var grid in realized) grid.Height = e.NewValue + 70;
    }

    private void Redraw(object sender, RoutedEventArgs e) => Redraw();
    private void Redraw()
    {
        UpdateHeaders();
        foreach (var grid in realized.ToArray()) Populate(grid);
        if (Inspect.IsVisible && Selected != null) ShowPath(Selected, currentPath ?? Selected.Base);
    }

    private async void Populate(Grid grid)
    {
        ResetGrid(grid);
        if (grid.DataContext is not TextureSet row || root == null) return;
        using var job = new CancellationTokenSource();
        grid.Tag = job;
        var token = job.Token;
        grid.Height = SizeSlider.Value + 70;
        var panel = new DockPanel();
        grid.Children.Add(panel);
        var heading = new DockPanel { Margin = new(10, 5, 10, 5) };
        var badge = Label("", "#75E3C2", 12);
        DockPanel.SetDock(badge, Dock.Right);
        heading.Children.Add(badge);
        var name = Label(row.Name, "#F1F5FD", 15);
        name.FontWeight = FontWeights.SemiBold;
        heading.Children.Add(name);
        var folder = Label("    /    " + row.Folder, "#A4B1C7", 12);
        folder.ToolTip = row.Key;
        heading.Children.Add(folder);
        DockPanel.SetDock(heading, Dock.Top);
        panel.Children.Add(heading);
        var tiles = new UniformGrid { Rows = 1 };
        panel.Children.Add(tiles);
        var ids = Columns();
        string baseRoot = root;
        try
        {
            // Coalesce rows recycled during a fast wheel or scrollbar jump.
            await Task.Delay(35, token);
            List<(int Id, Bundle Data)> shown = [];
            foreach (int id in ids)
            {
                token.ThrowIfCancellationRequested();
                var area = new DockPanel { Margin = new(5, 0, 5, 5), Background = ColorOf("#0C1119") };
                tiles.Children.Add(area);
                if (id != 0 && !row.Sources.ContainsKey(id))
                {
                    area.Children.Add(Center("—    No provider"));
                    continue;
                }
                var source = id == 0 ? null : row.Sources[id];
                await workers.WaitAsync(token);
                try
                {
                    token.ThrowIfCancellationRequested();
                    if (!row.Results.TryGetValue(id, out var data))
                    {
                        data = await Task.Run(() => row.Read(baseRoot, id, token), token);
                        token.ThrowIfCancellationRequested();
                        Accept(row, data);
                    }
                    if (HideRejected.IsChecked == true && review.Excluded(row.Key, data.Source))
                    {
                        area.Children.Add(Center("Excluded"));
                        continue;
                    }
                    var duplicate = shown.FirstOrDefault(pair => data.Duplicate(pair.Data));
                    shown.Add((id, data));
                    string? path = data.PreviewPath;
                    string? hash = path == null ? null : data.Hash(path);
                    bool valid = hash != null;
                    if (duplicate.Data != null && HideSame.IsChecked == true)
                        area.Children.Add(Center(duplicate.Id == 0 ? "Same as current" : $"Same as provider {duplicate.Id:00}"));
                    else if (path != null && hash != null)
                    {
                        if (!thumbnails.TryGetValue(hash, out var image))
                        {
                            var loaded = await Task.Run(() =>
                            {
                                var preview = Preview.Load(path, baseRoot, source, data.Maps[path].Size);
                                return (preview.Sample.Sha256, Image: preview.Image == null ? null : Shrink(preview.Image), preview.Detail);
                            }, token);
                            token.ThrowIfCancellationRequested();
                            if (loaded.Sha256 != hash) row.Changed = true;
                            if (loaded.Image == null || loaded.Sha256 != hash)
                            {
                                valid = false;
                                area.Children.Add(Center(loaded.Sha256 != hash ? "Changed · refresh" : loaded.Detail));
                            }
                            else
                            {
                                image = loaded.Image;
                                if (thumbnails.Count >= 128) thumbnails.Remove(thumbnails.Keys.First());
                                thumbnails[hash] = image;
                            }
                        }
                        if (valid) area.Children.Add(new Image { Source = image, Stretch = Stretch.Uniform, ToolTip = path + "\n" + hash });
                    }
                    else area.Children.Add(Center(data.Warning ?? "Unavailable"));
                    var action = ActionButton(id == 0 ? "Keep" : "Select", () => SelectBundle(row, id),
                        valid && !review.Excluded(row.Key, data.Source) && review.Get(row.Key)?.Locked != true);
                    action.Padding = new(9, 3, 9, 3);
                    if (review.Get(row.Key) is { Pending: false } decision && decision.Source?.Identity == data.Source.Identity)
                    {
                        action.Content = "✓  Chosen";
                        action.Style = (Style)FindResource("Primary");
                    }
                    var bar = new DockPanel { Background = ColorOf("#202C3A"), LastChildFill = true };
                    DockPanel.SetDock(action, Dock.Right);
                    bar.Children.Add(action);
                    string? warning = data.Warning ?? (id != 0 && row.NormalDiffers(data) ? "Normal differs" : null);
                    string caption = warning ?? (duplicate.Data != null ? "Identical" : $"{data.Maps.Count} maps");
                    if (review.Excluded(row.Key, data.Source)) caption = "Excluded";
                    var detail = Label("  " + caption, warning == null ? "#C4D0E2" : "#FFBF81", 12);
                    detail.ToolTip = Describe(row, data);
                    bar.Children.Add(detail);
                    DockPanel.SetDock(bar, Dock.Bottom);
                    area.Children.Insert(0, bar);
                }
                finally { workers.Release(); }
            }
            badge.Text = Summary(row);
            ScheduleStats();
            if (Selected == row) UpdateDecision();
        }
        catch (OperationCanceledException) { }
        catch (Exception) { if (!token.IsCancellationRequested) badge.Text = "Preview error · try Inspect"; }
        finally { if (grid.Tag == job) grid.Tag = null; }
    }

    private static string Describe(TextureSet row, Bundle data)
    {
        var lines = data.Maps.Select(pair => $"{pair.Key} · {pair.Value.Status}").ToList();
        if (data.Source.Id != 0 && row.Results.TryGetValue(0, out var baseline))
            foreach (string path in baseline.Maps.Keys.Except(data.Maps.Keys))
                lines.Add($"{path} · baseline only, not included");
        return string.Join("\n", lines);
    }

    private static TextBlock Center(string text)
    {
        var label = Label(text, "#9FACBF");
        label.HorizontalAlignment = HorizontalAlignment.Center;
        return label;
    }
}
