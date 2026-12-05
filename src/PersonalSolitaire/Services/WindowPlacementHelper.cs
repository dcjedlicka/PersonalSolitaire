using System.Windows;

namespace PersonalSolitaire.Services;

/// <summary>Saves and restores the main window's position, size and maximized state.</summary>
public static class WindowPlacementHelper
{
    public static WindowPlacement Capture(Window window)
    {
        // RestoreBounds is the normal-size rectangle even while maximized.
        var bounds = window.WindowState == WindowState.Normal
            ? new Rect(window.Left, window.Top, window.ActualWidth, window.ActualHeight)
            : window.RestoreBounds;
        return new WindowPlacement(bounds.Left, bounds.Top, bounds.Width, bounds.Height, window.WindowState == WindowState.Maximized);
    }

    /// <summary>Applies a saved placement, unless it would put the window off-screen (for example after a monitor was unplugged).</summary>
    public static void Apply(Window window, WindowPlacement? placement)
    {
        if (placement is null || placement.Width < window.MinWidth || placement.Height < window.MinHeight)
        {
            return;
        }

        var saved = new Rect(placement.Left, placement.Top, placement.Width, placement.Height);
        var desktop = new Rect(
            SystemParameters.VirtualScreenLeft, SystemParameters.VirtualScreenTop,
            SystemParameters.VirtualScreenWidth, SystemParameters.VirtualScreenHeight);
        var visible = Rect.Intersect(saved, desktop);
        if (visible.IsEmpty || visible.Width < 200 || visible.Height < 100)
        {
            return;
        }

        window.WindowStartupLocation = WindowStartupLocation.Manual;
        window.Left = saved.Left;
        window.Top = saved.Top;
        window.Width = saved.Width;
        window.Height = saved.Height;
        if (placement.IsMaximized)
        {
            window.WindowState = WindowState.Maximized;
        }
    }
}
