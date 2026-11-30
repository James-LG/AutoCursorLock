// Copyright (c) James La Novara-Gsell. All Rights Reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AutoCursorLock.App.Extensions;

using System.Windows;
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
    public static void RestorePlacement(this Window window, WindowPlacementModel? placement)
    {
        if (placement is null || !IsVisibleOnAnyMonitor(placement))
        {
            return;
        }

        // CenterScreen would override Left/Top.
        window.WindowStartupLocation = WindowStartupLocation.Manual;
        window.Left = placement.Left;
        window.Top = placement.Top;
        window.Width = placement.Width;
        window.Height = placement.Height;

        if (placement.IsMaximized)
        {
            window.WindowState = WindowState.Maximized;
        }
    }

    /// <summary>
    /// Captures a window's current position and size.
    /// </summary>
    /// <param name="window">The window to capture.</param>
    /// <returns>The placement, or null if the window has no valid bounds (for example it was never shown).</returns>
    public static WindowPlacementModel? CapturePlacement(this Window window)
    {
        var bounds = window.WindowState == WindowState.Normal
            ? new Rect(window.Left, window.Top, window.Width, window.Height)
            : window.RestoreBounds;

        // Bounds are NaN if the window was never shown, and NaN cannot be serialized.
        if (!double.IsFinite(bounds.Left) || !double.IsFinite(bounds.Top) || !double.IsFinite(bounds.Width) || !double.IsFinite(bounds.Height))
        {
            return null;
        }

        return new WindowPlacementModel(bounds.Left, bounds.Top, bounds.Width, bounds.Height, window.WindowState == WindowState.Maximized);
    }

    private static bool IsVisibleOnAnyMonitor(WindowPlacementModel placement)
    {
        var windowBounds = new Rect(placement.Left, placement.Top, placement.Width, placement.Height);
        var virtualScreen = new Rect(
            SystemParameters.VirtualScreenLeft,
            SystemParameters.VirtualScreenTop,
            SystemParameters.VirtualScreenWidth,
            SystemParameters.VirtualScreenHeight);

        windowBounds.Intersect(virtualScreen);
        return !windowBounds.IsEmpty && windowBounds.Width >= 100 && windowBounds.Height >= 50;
    }
}
