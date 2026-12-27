using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Anima.Viewer;

public partial class MainWindow
{
    private readonly List<Guid> pins = [];
    private readonly Shortlist shortlist = new();
    private int paneCount = 4;
    private bool fullscreen;
    private WindowState previousState;
    private IInputElement? previousFocus;
    private double previousScroll;
    private TextureSet? previousRow;
    private WindowStyle previousStyle;
    private ResizeMode previousResize;

    private void ChangeCount(object sender, SelectionChangedEventArgs e)
    {
        if (!IsLoaded || updating || PaneCount.SelectedItem is not int count || count == paneCount) return;
        paneCount = count;
        page = 0;
        NavigationChanged();
        Redraw();
        if (Inspect.IsVisible) Mode.Focus();
        else Files.Focus();
    }

    private void ToggleFullscreen(object sender, RoutedEventArgs e) => Fullscreen(!fullscreen);

    private void Fullscreen(bool enter)
    {
        if (enter == fullscreen) return;
        fullscreen = enter;
        if (enter)
        {
            previousRow = Selected;
            previousScroll = scrollOffset;
            previousState = WindowState;
            previousStyle = WindowStyle;
            previousResize = ResizeMode;
            previousFocus = Keyboard.FocusedElement;
            // A maximized framed window includes invisible resize borders.
            // Re-maximize after removing the frame so Windows recomputes the bounds.
            if (previousState == WindowState.Maximized) WindowState = WindowState.Normal;
            WindowStyle = WindowStyle.None;
            ResizeMode = ResizeMode.NoResize;
            WindowState = WindowState.Maximized;
            Focus();
        }
        else
        {
            WindowState = WindowState.Normal;
            WindowStyle = previousStyle;
            ResizeMode = previousResize;
            WindowState = previousState;
            LayoutChrome();
            if (previousFocus != null) Keyboard.Focus(previousFocus);
            previousFocus = null;
            if (previousRow == Selected)
            {
                Files.UpdateLayout();
                FindScroll(Files)?.ScrollToVerticalOffset(previousScroll);
            }
            previousRow = null;
        }
        Full.Content = enter ? "Exit  ·  Esc" : "Full  ·  F11";
        LayoutChrome();
    }

    private void LayoutChrome()
    {
        bool inspect = Inspect.Visibility == Visibility.Visible;
        Headers.Visibility = TileSize.Visibility = inspect ? Visibility.Collapsed : Visibility.Visible;
        InputsBar.Visibility = ProjectBar.Visibility = fullscreen || inspect && ActualHeight < 800
            ? Visibility.Collapsed : Visibility.Visible;
        Filters.Visibility = fullscreen || inspect && ActualWidth < 1280 ? Visibility.Collapsed : Visibility.Visible;
        Footer.Visibility = fullscreen || inspect && ActualHeight < 730 ? Visibility.Collapsed : Visibility.Visible;
        UpdateNotice();
    }

    private string failure = "";
    private bool verificationWarning;

    private void SelectionNotice(string message)
    {
        failure = message;
        UpdateNotice();
    }

    private void ReportVerification(string message, bool warning = false)
    {
        Verification.Text = message;
        verificationWarning = warning;
        UpdateNotice();
    }

    private void UpdateNotice()
    {
        bool compact = ProjectBar.Visibility == Visibility.Collapsed;
        List<string> messages = [];
        if (failure.Length > 0) messages.Add(failure);
        if (compact && sources.Any(s => s.Provider.Error != null))
            messages.Add("Provider unavailable · refresh to retry");
        if (compact && verificationWarning) messages.Add(Verification.Text);
        Notice.Text = string.Join("   ·   ", messages);
        Notice.Visibility = messages.Count == 0 ? Visibility.Collapsed : Visibility.Visible;
    }

    private void UpdateHeaders()
    {
        Headers.Children.Clear();
        int[] available = sources.Where(s => s.Paths.Any() || s.Provider.Error != null).Select(s => s.Provider.Id).ToArray();
        columnPages = ProviderColumns.Pages(available, relevant ?? [], pins.Select(Slot).ToArray(), FilterId, paneCount);
        page = Math.Clamp(page, 0, columnPages.Length - 1);
        int[] ids = PageIds();
        Previous.IsEnabled = page > 0;
        Next.IsEnabled = page + 1 < columnPages.Length;
        var others = (relevant ?? []).Except(ids).Intersect(available).ToArray();
        Page.Text = $"{page + 1} / {columnPages.Length}" + (others.Length > 0 ? $"  ·  +{others.Length}" : "");
        Page.ToolTip = others.Length == 0 ? "Page through all providers" :
            "Relevant on other pages: " + string.Join(", ", others.Select(i => ShortName(sources[i - 1].Provider.Origin)));
        foreach (int id in ids)
            Headers.Children.Add(ProviderHeading(id, Headers.Children.Count + 1));
    }

    private DockPanel ProviderHeading(int id, int number)
    {
        var title = new DockPanel { Margin = new(7, 4, 7, 4) };
        var provider = id == 0 ? null : sources[id - 1].Provider;
        if (provider != null && FilterId == 0)
        {
            var button = ActionButton(pins.Contains(provider.Reference) ? "Unpin" : "Pin", () =>
            {
                NavigationChanged();
                if (!pins.Remove(provider.Reference)) pins.Add(provider.Reference);
                page = 0;
                Redraw();
            });
            button.Padding = new(7, 3, 7, 3);
            DockPanel.SetDock(button, Dock.Right);
            title.Children.Add(button);
        }
        if (provider != null && Inspect.IsVisible)
        {
            var hide = ActionButton("Hide", () =>
            {
                shortlist.Hidden.Add(provider.Reference);
                RefreshShortlist();
            });
            hide.Padding = new(7, 3, 7, 3);
            hide.ToolTip = "Hide only for this comparison. No decision or exclusion.";
            DockChild(title, hide, Dock.Right);
        }
        string name = provider == null ? "Current" : $"{id:00}  {ShortName(provider.Origin)}";
        if (provider?.Error != null) name = "Unavailable · " + name;
        var text = Label($"{number}    {name}", id == 0 ? "#75E3C2" : "#C6BEFF", 14);
        text.FontWeight = FontWeights.SemiBold;
        text.ToolTip = provider?.Origin ?? root;
        title.Children.Add(text);
        return title;
    }

    private void UpdateHidden()
    {
        HiddenMenu.ContextMenu = null;
        int count = shortlist.Hidden.Count;
        HiddenMenu.Visibility = count == 0 ? Visibility.Collapsed : Visibility.Visible;
        HiddenMenu.Content = $"Hidden · {count}  ▾";
    }

    private void RefreshShortlist()
    {
        UpdateHidden();
        if (Selected != null) ShowPath(Selected, currentPath ?? Selected.Base);
    }

    private void RestoreMenu(object sender, RoutedEventArgs e)
    {
        var menu = new ContextMenu { PlacementTarget = HiddenMenu };
        void Offer(string title, Action restore)
        {
            var item = new MenuItem { Header = title };
            item.Click += (_, _) => { restore(); RefreshShortlist(); };
            menu.Items.Add(item);
        }
        Offer("Restore all", shortlist.Hidden.Clear);
        foreach (var key in shortlist.Hidden)
        {
            int slot = Slot(key);
            if (slot > 0) Offer($"Restore {slot:00}  {ShortName(sources[slot - 1].Provider.Origin)}",
                () => shortlist.Hidden.Remove(key));
        }
        HiddenMenu.ContextMenu = menu;
        menu.IsOpen = true;
    }

    private void BeginGrid()
    {
        (Panes.Columns, Panes.Rows) = ProviderColumns.Grid(Columns().Length);
    }

    private void Placeholder(int id, string message)
    {
        var panel = new DockPanel();
        DockChild(panel, ProviderHeading(id, Panes.Children.Count + 1), Dock.Top);
        panel.Children.Add(Center(message));
        Panes.Children.Add(panel);
    }
}
