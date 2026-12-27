using System.Windows;
using System.Windows.Controls;

namespace Anima.Viewer;

public partial class MainWindow
{
    private void PreviewExport(object sender, RoutedEventArgs e)
    {
        if (root == null || indexing || restoring || choosing || saving) return;
        StopScan();
        var body = new DockPanel { Margin = new(22) };
        var dialog = ReviewWindow("Export preview", body);
        var title = Label("Loose output   /   " + projectName, "#EDF2FA", 23);
        title.FontWeight = FontWeights.SemiBold;
        DockChild(body, title, Dock.Top);
        var counts = Label("Checking original sources and baseline…", "#75E3C2", 15);
        counts.Margin = new(0, 6, 0, 12);
        DockChild(body, counts, Dock.Top);
        var hint = Label("Target path and archive member    /    Provider and map role    /    Build decision", "#AABCD1");
        DockChild(body, hint, Dock.Top);
        var foot = new DockPanel { Margin = new(0, 12, 0, 0) };
        var close = ActionButton("Close", dialog.Close);
        DockChild(foot, close, Dock.Right);
        var message = Label("Loose paths affect every material using them. Hover over a path for its approved hash.", "#AABCD1");
        foot.Children.Add(message);
        DockChild(body, foot, Dock.Bottom);
        var list = new ListBox
        {
            Background = Background, BorderThickness = new Thickness(0), Margin = new(0, 8, 0, 0),
            HorizontalContentAlignment = HorizontalAlignment.Stretch,
            ItemTemplate = (DataTemplate)FindResource("ExportRow")
        };
        ScrollViewer.SetHorizontalScrollBarVisibility(list, ScrollBarVisibility.Disabled);
        body.Children.Add(list);
        using var cancel = new CancellationTokenSource();
        dialog.Closed += (_, _) => cancel.Cancel();
        dialog.Loaded += async (_, _) =>
        {
            try
            {
                var token = cancel.Token;
                var data = ProjectData.Capture(projectName, root, game, sources, inputs, review.Snapshot,
                    CurrentView(), generation, items);
                var plan = await Task.Run(() => ExportPlan.Create(data, launchData, token));
                if (token.IsCancellationRequested) return;
                list.ItemsSource = plan.Lines;
                counts.Text = $"{plan.Files.Length:N0} files to copy    /    {plan.Blocked:N0} sets blocked    /    " +
                    $"{plan.Pending:N0} pending or deferred    ·    All project choices";
            }
            catch (OperationCanceledException) { }
            catch (Exception) { counts.Text = "Cannot verify this project · refresh the inputs and retry"; }
        };
        dialog.ShowDialog();
    }
}
