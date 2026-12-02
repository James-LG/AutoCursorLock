// Copyright (c) James La Novara-Gsell. All Rights Reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AutoCursorLock.App.Extensions;

using System.Windows;
using System.Windows.Media;
using AutoCursorLock.Sdk.Models;

/// <summary>
/// Extensions for remembering the position and size of windows.
/// </summary>
public static class WindowPlacementExtensions
{
    /// <summary>
    /// Restores a window's saved position and size, if there is one and it is still visible on a monitor.
    /// </summary>
    /// <param name="window">The window to restore.</param>
    /// <param name="placement">The saved placement, if any.</param>
    /// <returns>Whether the placement was applied.</returns>
    public static bool RestorePlacement(this Window window, WindowPlacementModel? placement)
    {
        if (placement is null || !IsVisibleOnAnyMonitor(window, placement))
        {
            return false;
        }

        // CenterScreen would override Left/Top.
        window.WindowStartupLocation = WindowStartupLocation.Manual;
        window.Left = placement.Left;
        window.Top = placement.Top;
        window.Width = placement.Width;
        window.Height = placement.Height;

        if (placement.IsMaximized)
        {
            // Maximizing before the window handle exists maximizes on the primary monitor instead of the saved one.
            window.SourceInitialized += (_, _) => window.WindowState = WindowState.Maximized;
        }

        return true;
    }

    /// <summary>
    /// Captures a window's current position and size.
    /// </summary>
    /// <param name="window">The window to capture.</param>
    /// <param name="wasMaximizedBeforeMinimize">Whether the window was maximized before it was minimized.</param>
    /// <returns>The placement, or null if the window has no valid bounds (for example it was never shown).</returns>
    public static WindowPlacementModel? CapturePlacement(this Window window, bool wasMaximizedBeforeMinimize = false)
    {
        var bounds = window.WindowState == WindowState.Normal
            ? new Rect(window.Left, window.Top, window.Width, window.Height)
            : window.RestoreBounds;

        // Bounds are NaN if the window was never shown, and NaN cannot be serialized.
        if (!double.IsFinite(bounds.Left) || !double.IsFinite(bounds.Top) || !double.IsFinite(bounds.Width) || !double.IsFinite(bounds.Height))
        {
            return null;
        }

        // When closed while minimized, keep the maximized state the window had before it was minimized.
        var isMaximized = window.WindowState == WindowState.Maximized || (window.WindowState == WindowState.Minimized && wasMaximizedBeforeMinimize);

        return new WindowPlacementModel(bounds.Left, bounds.Top, bounds.Width, bounds.Height, isMaximized);
    }

    private static bool IsVisibleOnAnyMonitor(Window window, WindowPlacementModel placement)
    {
        var windowBounds = new Rect(placement.Left, placement.Top, placement.Width, placement.Height);

        // Screen.WorkingArea is in physical pixels; window bounds are in device-independent units.
        var dpi = VisualTreeHelper.GetDpi(window);

        // Check each real monitor's work area, not the virtual screen, so gaps between monitors don't count as visible.
        foreach (var screen in System.Windows.Forms.Screen.AllScreens)
        {
            var workArea = screen.WorkingArea;
            var visibleBounds = Rect.Intersect(windowBounds, new Rect(workArea.Left / dpi.DpiScaleX, workArea.Top / dpi.DpiScaleY, workArea.Width / dpi.DpiScaleX, workArea.Height / dpi.DpiScaleY));

            if (!visibleBounds.IsEmpty && visibleBounds.Width >= 100 && visibleBounds.Height >= 50)
            {
                return true;
            }
        }

        return false;
    }
}
