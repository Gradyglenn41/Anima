using System.Windows;
using System.Windows.Controls;

namespace Anima.Viewer;

public partial class MainWindow
{
    private async void PreviewExport(object sender, RoutedEventArgs e)
    {
        if (root == null || indexing || restoring || choosing || saving) return;
        StopScan();
        if ((dirty || destination == null || projectId == Guid.Empty) && !await Save(false)) return;
        if (destination == null || digest == null) return;
        string project = destination, expected = digest;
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
        using var cancel = new CancellationTokenSource();
        ExportPlan? preview = null;
        bool building = false;
        var close = ActionButton("Close", () =>
        {
            if (building) cancel.Cancel();
            else dialog.Close();
        });
        var message = Label("Loose paths affect every material using them. Hover over a path for its approved hash.", "#AABCD1");
        var build = new Button { Content = "Build", IsEnabled = false, Style = (Style)FindResource("Primary") };
        build.Click += async (_, _) =>
        {
            if (preview == null || building) return;
            building = true;
            build.IsEnabled = false;
            close.Content = "Cancel";
            var plan = preview;
            int total = plan.Files.Length;
            try
            {
                message.Text = "Verifying and staging approved files…";
                var progress = new Progress<int>(n =>
                {
                    if (building) message.Text = $"Staging {n:N0} of {total:N0} files";
                });
                var checking = new Progress<string>(stage =>
                {
                    if (building) message.Text = stage;
                });
                string path = await Task.Run(() => LooseBuild.Publish(project, expected, launchData, plan,
                    cancel.Token, progress, checking));
                BuildRecord.Attach(items, plan.Files);
                message.Text = $"Built Anima Output    ·    {total:N0} files verified    ·    Hover for folder";
                message.ToolTip = path;
                Status.Text = message.Text;
                Status.ToolTip = path;
            }
            catch (OperationCanceledException) { message.Text = "Canceled · previous build retained"; }
            catch (Exception) { message.Text = "Build failed · check inputs and destination, then reopen preview"; }
            finally { building = false; close.Content = "Close"; }
        };
        DockChild(foot, close, Dock.Right);
        DockChild(foot, build, Dock.Right);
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
        dialog.Closing += (_, args) =>
        {
            if (building) { args.Cancel = true; cancel.Cancel(); }
        };
        dialog.Closed += (_, _) => cancel.Cancel();
        dialog.Loaded += async (_, _) =>
        {
            try
            {
                var token = cancel.Token;
                var progress = new Progress<string>(stage =>
                {
                    if (!token.IsCancellationRequested && preview == null) counts.Text = stage;
                });
                var plan = await Task.Run(() => LooseBuild.Preview(project, expected, launchData, token, progress));
                if (token.IsCancellationRequested) return;
                preview = plan;
                list.ItemsSource = plan.Lines;
                int total = plan.Files.Length;
                int removed = plan.Prior?.Files.Select(f => f.Path).Except(plan.Files.Select(f => f.Path)).Count() ?? 0;
                build.Content = total == 0 ? "Rebuild empty" : plan.Blocked > 0 ? $"Build {total} only" :
                    total == 1 ? "Build 1 file" : $"Build {total} files";
                build.IsEnabled = !otherGame && (total > 0 || plan.Prior != null && plan.Blocked == 0);
                if (plan.Blocked > 0 || removed > 0)
                    message.Text = $"Clean rebuild removes {removed} previous files. Blocked sets are omitted.";
                build.ToolTip = LooseBuild.Folder(project);
                counts.Text = $"Copy {total:N0}    /    Blocked sets {plan.Blocked:N0}    /    " +
                    $"{plan.Pending:N0} pending or deferred    ·    All project choices";
            }
            catch (OperationCanceledException) { }
            catch (Exception) { counts.Text = "Cannot verify project or output ownership · check files and try Save As"; }
        };
        dialog.ShowDialog();
    }
}
