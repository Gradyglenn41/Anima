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

    private BatchCursor? batchCursor;

    private void ReviewBatch(object sender, RoutedEventArgs e)
    {
        if (root == null || indexing || restoring || choosing || scope.Length == 0) return;
        BatchNotice.Visibility = Visibility.Collapsed;
        StopScan();
        var keys = scope.Select(r => r.Key).ToHashSet();
        var filter = ReferenceFor(FilterId);
        var queue = new BatchQueue(review, scope, filter);
        var history = new Review.BatchHistory(review);
        int stamp = generation;
        var lane = BatchLane.Pending;
        TextureSet[] displayed = [];
        List<Proposal> ready = [];
        int offset = 0;
        bool busy = false;
        var body = new DockPanel { Margin = new(20) };
        var window = ReviewWindow("Review batch", body);
        var header = new DockPanel { Margin = new(0, 0, 0, 6) };
        var tabs = new StackPanel { Orientation = Orientation.Horizontal };
        DockChild(header, tabs, Dock.Right);
        header.Children.Add(Label("Review defaults", "#EDF2FA", 23));
        DockChild(body, header, Dock.Top);
        var counts = Label("", "#AABCD1", 14);
        DockChild(body, counts, Dock.Top);
        var foot = new DockPanel { Margin = new(0, 10, 0, 0) };
        var status = Label("", "#FFC184");
        var cards = new UniformGrid { Rows = 3, Columns = 2 };
        var proceed = new Button { Style = (Style)FindResource("Primary") };
        var undo = new Button { Content = "Undo" };
        var redo = new Button { Content = "Redo" };
        var previousPage = new Button { Content = "Previous" };
        var nextPage = new Button { Content = "Next" };
        DockChild(foot, ActionButton("Close", window.Close), Dock.Right);
        foreach (var b in new[] { proceed, nextPage, previousPage, redo, undo })
            DockChild(foot, b, Dock.Right);
        foot.Children.Add(status);
        DockChild(body, foot, Dock.Bottom);
        body.Children.Add(cards);
        foreach (var target in Enum.GetValues<BatchLane>())
            tabs.Children.Add(ActionButton("", () => Load(target, 0)));

        previousPage.Click += (_, _) => Load(lane, Math.Max(0, offset - BatchQueue.Size));
        nextPage.Click += (_, _) => Load(lane, Math.Max(0, Array.FindIndex(queue.Rows(lane),
            r => string.CompareOrdinal(r.Key, displayed[^1].Key) > 0)));
        undo.Click += (_, _) => Move(false);
        redo.Click += (_, _) => Move(true);
        window.PreviewKeyDown += (_, args) =>
        {
            if (System.Windows.Input.Keyboard.Modifiers != System.Windows.Input.ModifierKeys.Control ||
                args.Key is not (System.Windows.Input.Key.Z or System.Windows.Input.Key.Y)) return;
            args.Handled = true;
            if (!busy && !args.IsRepeat) Move(args.Key == System.Windows.Input.Key.Y);
        };
        proceed.Click += (_, _) => Continue();
        window.Loaded += (_, _) => Load(BatchLane.Pending, 0, batchCursor);
        window.ShowDialog();
        FilterPaths(Selected?.Key);

        void Move(bool forward)
        {
            if (busy || history.Move(forward) is not string key) return;
            var d = review.Get(key);
            var anchor = d is { Pending: true, Source: { } p } ? new BatchCursor(key, p.Reference) : null;
            Load(d?.Lane ?? BatchLane.Pending, 0, anchor);
        }

        void SetBusy(string message)
        {
            busy = true;
            cards.IsEnabled = tabs.IsEnabled = proceed.IsEnabled = undo.IsEnabled = redo.IsEnabled =
                nextPage.IsEnabled = previousPage.IsEnabled = false;
            status.Text = message;
        }

        void Update()
        {
            busy = false;
            cards.IsEnabled = tabs.IsEnabled = true;
            int total = 0;
            foreach (var target in Enum.GetValues<BatchLane>())
            {
                var tab = (Button)tabs.Children[(int)target];
                int n = queue.Rows(target).Length;
                total += n;
                tab.Content = $"{target}   {n:N0}";
                if (target == lane) tab.Style = (Style)FindResource("Primary");
                else tab.ClearValue(StyleProperty);
            }
            int guarded = keys.Count(k => !queue.Includes(k) && (review.Get(k) is { Pending: false }
                or { Locked: true } or { Exceptions.Count: > 0 } || review.Snapshot.Exclusions.Any(x => x.Key == k)));
            counts.Text = $"Scope   {keys.Count:N0} sets    /    {total:N0} affected    /    {guarded:N0} protected    /    {keys.Count - total - guarded:N0} skipped";
            undo.IsEnabled = history.CanUndo;
            redo.IsEnabled = history.CanRedo;
            var remaining = queue.Rows(lane);
            var last = displayed.LastOrDefault();
            if (lane == BatchLane.Pending && last != null)
            {
                var first = displayed.FirstOrDefault(r => review.Get(r.Key)?.Lane == BatchLane.Pending);
                Bookmark(first == null ? queue.After(last.Key) : queue.Position(first));
            }
            previousPage.IsEnabled = offset > 0 && remaining.Length > 0;
            nextPage.IsEnabled = last != null && remaining.Any(r => string.CompareOrdinal(r.Key, last.Key) > 0);
            proceed.IsEnabled = displayed.Length > 0;
            proceed.Content = lane != BatchLane.Pending ? "Retry shown" : ready.Count == 0
                ? "Continue" : $"Approve & Continue  ·  {ready.Count}";
            status.Text = displayed.Length == 0
                ? lane != BatchLane.Pending ? $"No {lane.ToString().ToLowerInvariant()} cards here"
                    : total > 0 ? "End of pass · review blocked or deferred cards" : "No pending cards in scope"
                : lane == BatchLane.Pending ? $"{ready.Count} ready of {displayed.Length} shown  ·  Only ready cards will be approved"
                    : "Retry refreshes inputs and returns these cards for review";
        }

        void Bookmark(BatchCursor? position)
        {
            if (batchCursor != position) { batchCursor = position; MarkDirty(); }
        }

        async void Load(BatchLane target, int start, BatchCursor? anchor = null, string[]? only = null)
        {
            lane = target;
            SetBusy("Loading cards…");
            ready.Clear();
            cards.Children.Clear();
            var rows = queue.Rows(lane);
            offset = anchor == null ? start : Math.Max(0, Array.FindIndex(rows, r => queue.Position(r) == anchor));
            if (offset >= rows.Length) offset = 0;
            displayed = only == null ? queue.Page(lane, rows.Length > 0 ? queue.Position(rows[offset]) : null)
                : rows.Where(r => only.Contains(r.Key)).Take(BatchQueue.Size).ToArray();
            if (lane == BatchLane.Pending) Bookmark(displayed.Length == 0 ? null : queue.Position(displayed[0]));
            try
            {
                foreach (var row in displayed)
                {
                    var pending = review.Get(row.Key)!;
                    status.Text = $"Reading card {cards.Children.Count + 1} / {displayed.Length}";
                    var card = await Task.Run(() => ReadCard(row, pending, root, game, otherGame));
                    if (!window.IsVisible) return;
                    if (lane == BatchLane.Pending)
                    {
                        if (card.Choice.Blocker == null) ready.Add(card.Choice);
                        else review.Block(card.Choice);
                    }
                    var tile = Card(card, lane == BatchLane.Pending ? button =>
                    {
                        review.Postpone(row.Key);
                        ready.Remove(card.Choice);
                        button.Content = "Deferred";
                        button.IsEnabled = false;
                        Update();
                    } : null);
                    cards.Children.Add(tile);
                }
                Update();
            }
            catch (Exception) { Failed(); }
        }

        void Failed()
        {
            displayed = [];
            cards.Children.Clear();
            ready.Clear();
            Update();
            cards.IsEnabled = false;
            status.Text = "Cannot verify this page · refresh and retry";
        }

        async void Continue()
        {
            if (busy || displayed.Length == 0) return;
            SetBusy("Rechecking displayed choices…");
            bool SameScope() => stamp == generation && queue.SameScope(scope, ReferenceFor(FilterId));
            void Reopen()
            {
                BatchNotice.Visibility = Visibility.Visible;
                window.Close();
            }
            try
            {
                if (!SameScope()) { Reopen(); return; }
                if (lane != BatchLane.Pending)
                {
                    var retry = displayed.Select(queue.Position).ToArray();
                    await Index(Selected?.Key);
                    if (!window.IsVisible) return;
                    if (generation == stamp) { Failed(); return; }
                    var refreshed = queue.RetryAfterRefresh(scope, ReferenceFor(FilterId), retry);
                    if (refreshed == null) { Reopen(); return; }
                    stamp = generation;
                    queue = refreshed;
                    Load(BatchLane.Pending, 0, only: retry.Select(c => c.Key).ToArray());
                    return;
                }
                if (ready.Count > 0)
                {
                    var page = ready.ToArray();
                    bool valid = await Task.Run(() => BatchQueue.Recheck(page, root, game, otherGame, inputs, sources));
                    if (!window.IsVisible) return;
                    if (!SameScope()) { Reopen(); return; }
                    if (!valid || !review.Approve(page, generation))
                    {
                        foreach (var p in page) review.Block(p with { Blocker = "Evidence changed · retry page" });
                        Failed();
                        return;
                    }
                    foreach (var p in page)
                    {
                        var row = displayed.Single(r => r.Key == p.Key);
                        row.Results[0] = p.Current;
                        row.Results[p.Pick!.Source.Id] = p.Pick;
                        row.Changed = false;
                        previous.Remove(row.Key);
                    }
                    Status.Text = $"Approved {page.Length} sets · Ctrl+Z undoes this page";
                }
                Load(BatchLane.Pending, 0, queue.After(displayed[^1].Key));
            }
            catch (Exception) { if (window.IsVisible) Failed(); }
        }
    }

    private record BatchCard(Proposal Choice, BitmapSource? Current, BitmapSource? Color, BitmapSource? Normal);

    private static BatchCard ReadCard(TextureSet row, Decision pending, string root, bool game, bool mismatch)
    {
        var choice = Proposal.Read(row, pending, root, game, mismatch);
        BitmapSource? ImageFor(Bundle? bundle, string? path)
        {
            if (path == null || bundle?.Hash(path) is not string hash) return null;
            var image = Preview.Load(path, root, row.Sources.GetValueOrDefault(bundle.Source.Id),
                bundle.Maps[path].Size, 256);
            return image.Sample.Sha256 == hash && image.Image != null ? DdsPreview.Fit(image.Image, 216) : null;
        }
        var current = ImageFor(choice.Current, row.Base);
        var color = ImageFor(choice.Pick, row.Base);
        var normal = ImageFor(choice.Pick, choice.Pick?.Maps.Keys.FirstOrDefault(Bundle.IsNormal));
        if (choice.Blocker == null && (color == null || normal == null ||
            current == null && choice.Current.Hash(row.Base) != null))
            choice = choice with { Blocker = "Preview changed or unreadable" };
        return new(choice, current, color, normal);
    }

    private Border Card(BatchCard card, Action<Button>? defer)
    {
        var choice = card.Choice;
        var body = new DockPanel { Margin = new(12, 8, 12, 8) };
        var name = Label(choice.Key, "#EDF2FA", 14);
        name.ToolTip = choice.Key;
        var heading = new DockPanel();
        if (defer != null)
        {
            var button = new Button { Content = "Defer", Padding = new(9, 2, 9, 2) };
            button.Click += (_, _) => defer(button);
            DockChild(heading, button, Dock.Right);
        }
        heading.Children.Add(name);
        DockChild(body, heading, Dock.Top);
        var p = choice.Pending.Source!;
        var note = choice.Pending.Hold ?? choice.Blocker ?? $"Ready  ·  {choice.Pick!.Maps.Count} maps";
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
