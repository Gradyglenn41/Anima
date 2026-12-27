using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Anima.Viewer;

public partial class MainWindow
{
    private int paneCount = 4;
    private bool fullscreen;
    private WindowState previousState;
    private IInputElement? previousFocus;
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
            previousState = WindowState;
            previousStyle = WindowStyle;
            previousResize = ResizeMode;
            previousFocus = Keyboard.FocusedElement;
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
    }

    private void UpdateHeaders()
    {
        Headers.Children.Clear();
        int[] available = sources.Where(s => s.Paths.Any()).Select(s => s.Provider.Id).ToArray();
        columnPages = ProviderColumns.Pages(available, relevant ?? [], pin, FilterId, paneCount);
        page = Math.Clamp(page, 0, columnPages.Length - 1);
        int[] ids = Columns();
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
            var button = ActionButton(pin == id ? "Unpin" : "Pin", () =>
            {
                NavigationChanged();
                pin = pin == id ? 0 : id;
                page = 0;
                Redraw();
            });
            button.Padding = new(7, 3, 7, 3);
            DockPanel.SetDock(button, Dock.Right);
            title.Children.Add(button);
        }
        string name = provider == null ? "Current" : $"{id:00}  {ShortName(provider.Origin)}";
        if (provider?.Error != null) name = "Unavailable · " + name;
        var text = Label($"{number}    {name}", id == 0 ? "#75E3C2" : "#C6BEFF", 14);
        text.FontWeight = FontWeights.SemiBold;
        text.ToolTip = provider?.Origin ?? root;
        title.Children.Add(text);
        return title;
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
