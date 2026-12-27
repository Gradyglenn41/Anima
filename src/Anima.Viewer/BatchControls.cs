using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media.Imaging;

namespace Anima.Viewer;

public partial class MainWindow
{
    private Window ReviewWindow(string title, UIElement body) => new()
    {
        Owner = this, Title = title, Content = body,
        Width = Math.Min(1190, SystemParameters.WorkArea.Width),
        Height = Math.Min(790, SystemParameters.WorkArea.Height),
        WindowStartupLocation = WindowStartupLocation.CenterOwner,
        Background = Background, Foreground = Foreground, FontFamily = FontFamily, FontSize = 14
    };

    private static void DockChild(DockPanel panel, UIElement child, Dock side)
    {
        DockPanel.SetDock(child, side);
        panel.Children.Add(child);
    }

    private void ReviewBatch(object sender, RoutedEventArgs e)
    {
        if (root == null || indexing || restoring || choosing || scope.Length == 0) return;
        StopScan();
        var rows = scope.Where(row => review.Get(row.Key) is { Pending: true, Source: { } p } &&
            (FilterId == 0 || p.Reference == ReferenceFor(FilterId)) && review.Eligible(row.Key, p)).ToArray();
        int guarded = scope.Count(r => review.Get(r.Key) is { Pending: false } or { Locked: true } or
            { Exceptions.Count: > 0 } || review.Snapshot.Exclusions.Any(x => x.Key == r.Key) && review.Get(r.Key) == null);
        int skipped = scope.Length - rows.Length - guarded;
        const int size = 6;
        int page = 0, pages = Math.Max(1, (rows.Length + size - 1) / size);
        var body = new DockPanel { Margin = new(22) };
        var window = ReviewWindow("Review batch", body);
        var title = Label("Pending defaults", "#EDF2FA", 24);
        title.FontWeight = FontWeights.SemiBold;
        DockChild(body, title, Dock.Top);
        var counts = Label($"Scan scope   ·   {rows.Length:N0} affected    /    {guarded:N0} protected    /    {skipped:N0} skipped",
            "#AABCD1", 15);
        counts.Margin = new(0, 5, 0, 14);
        DockChild(body, counts, Dock.Top);
        var foot = new DockPanel { Margin = new(0, 14, 0, 0) };
        var status = Label("", "#FFC184", 14);
        var cards = new UniformGrid { Rows = 3, Columns = 2 };
        List<Proposal> ready = [];
        var approve = ActionButton("Approve page", () =>
        {
            if (!review.Approve(ready, generation)) { status.Text = "Scope changed · reopen review"; return; }
            foreach (var proposal in ready)
            {
                var row = rows.First(r => r.Key == proposal.Key);
                row.Results[0] = proposal.Current;
                row.Results[proposal.Pick!.Source.Id] = proposal.Pick;
                row.Changed = false;
                previous.Remove(row.Key);
            }
            window.Close();
            FilterPaths(Selected?.Key);
            Status.Text = $"Approved {ready.Count} sets · Ctrl+Z undoes this page";
        });
        approve.Style = (Style)FindResource("Primary");
        var back = new Button { Content = "Previous" };
        var next = new Button { Content = "Next" };
        back.Click += (_, _) => Load(--page);
        next.Click += (_, _) => Load(++page);
        DockChild(foot, approve, Dock.Right);
        DockChild(foot, next, Dock.Right);
        DockChild(foot, back, Dock.Right);
        foot.Children.Add(status);
        DockChild(body, foot, Dock.Bottom);
        body.Children.Add(cards);
        window.Loaded += (_, _) => Load(0);
        window.ShowDialog();

        async void Load(int index)
        {
            approve.IsEnabled = back.IsEnabled = next.IsEnabled = false;
            ready.Clear();
            cards.Children.Clear();
            status.Text = "Reading displayed sets…";
            int blocked = 0;
            try
            {
                foreach (var row in rows.Skip(index * size).Take(size))
                {
                    var pending = review.Get(row.Key)!;
                    var card = await Task.Run(() => ReadCard(row, pending, root, game, otherGame));
                    if (!window.IsVisible) return;
                    if (card.Choice.Blocker == null) ready.Add(card.Choice);
                    else blocked++;
                    cards.Children.Add(Card(card));
                }
                approve.Content = $"Approve {ready.Count} shown";
                approve.IsEnabled = ready.Count != 0;
                status.Text = rows.Length == 0 ? "No pending choices here · use Defaults in Inspect" :
                    $"Page {index + 1} of {pages}    ·    {blocked} blocked here    ·    Only this page will be approved";
            }
            catch (Exception) { status.Text = "Cannot read page · refresh inputs"; }
            back.IsEnabled = index > 0;
            next.IsEnabled = index + 1 < pages;
        }
    }

    private record BatchCard(Proposal Choice, BitmapSource? Current, BitmapSource? Color, BitmapSource? Normal);

    private static BatchCard ReadCard(TextureSet row, Decision pending, string root, bool game, bool mismatch)
    {
        var choice = Proposal.Read(row, pending, root, game, mismatch);
        BitmapSource? ImageFor(Bundle? bundle, string? path)
        {
            if (path == null || bundle?.Hash(path) is not string hash) return null;
            var image = Preview.Load(path, root, row.Sources.GetValueOrDefault(bundle.Source.Id));
            return image.Sample.Sha256 == hash && image.Image != null ? Shrink(image.Image) : null;
        }
        var current = ImageFor(choice.Current, row.Base);
        var color = ImageFor(choice.Pick, row.Base);
        var normal = ImageFor(choice.Pick, choice.Pick?.Maps.Keys.FirstOrDefault(Bundle.IsNormal));
        if (choice.Blocker == null && (color == null || normal == null ||
            current == null && choice.Current.Hash(row.Base) != null))
            choice = choice with { Blocker = "Preview changed or unreadable" };
        return new(choice, current, color, normal);
    }

    private Border Card(BatchCard card)
    {
        var choice = card.Choice;
        var body = new DockPanel { Margin = new(12, 8, 12, 8) };
        var name = Label(choice.Key, "#EDF2FA", 14);
        name.ToolTip = choice.Key;
        DockChild(body, name, Dock.Top);
        var p = choice.Pending.Source!;
        var note = choice.Blocker ?? $"Ready  ·  {choice.Pick!.Maps.Count} maps";
        var caption = Label($"{note}    /    {p.Id:00}  {ShortName(p.Origin)}    ·    {choice.Pending.Scope}",
            choice.Blocker == null ? "#75E3C2" : "#FFC184", 13);
        caption.ToolTip = caption.Text;
        DockChild(body, caption, Dock.Bottom);
        var images = new UniformGrid { Rows = 1 };
        foreach (var (title, image) in new[] { ("Current", card.Current), ("Proposed", card.Color), ("Normal", card.Normal) })
        {
            var column = new DockPanel { Margin = new(2, 4, 2, 4) };
            DockChild(column, Label(title, "#AABCD1", 12), Dock.Top);
            column.Children.Add(image == null ? Center("Unavailable") : new Image { Source = image });
            images.Children.Add(column);
        }
        body.Children.Add(images);
        return new Border { Child = body, Background = ColorOf("#1B2532"), CornerRadius = new(8), Margin = new(4) };
    }
}
