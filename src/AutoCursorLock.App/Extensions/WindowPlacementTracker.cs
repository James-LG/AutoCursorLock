// Copyright (c) James La Novara-Gsell. All Rights Reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AutoCursorLock.App.Extensions;

using System;
using System.ComponentModel;
using System.Windows;
using AutoCursorLock.Sdk.Models;

/// <summary>
/// Restores a window's saved position and size, and reports its placement when it closes.
/// </summary>
/// <remarks>
/// Tracks whether the window was maximized before it was minimized, so that state survives closing while minimized
/// and restoring from the notification area. Windows cannot report this for a window that started minimized and was never shown.
/// </remarks>
public sealed class WindowPlacementTracker
{
    private readonly Window window;
    private readonly Action<WindowPlacementModel> savePlacement;

    /// <summary>
    /// Initializes a new instance of the <see cref="WindowPlacementTracker"/> class.
    /// Call it from the window's constructor, before the window handle is created.
    /// </summary>
    /// <param name="window">The window to track.</param>
    /// <param name="savedPlacement">The saved placement to restore, if any.</param>
    /// <param name="savePlacement">Called with the window's placement when it closes.</param>
    public WindowPlacementTracker(Window window, WindowPlacementModel? savedPlacement, Action<WindowPlacementModel> savePlacement)
    {
        this.window = window;
        this.savePlacement = savePlacement;

        // The restored maximize is deferred until the window handle exists, so seed from the saved placement.
        WasMaximizedBeforeMinimize = window.RestorePlacement(savedPlacement) && savedPlacement!.IsMaximized;

        window.StateChanged += OnStateChanged;
        window.Closing += OnClosing;
    }

    /// <summary>
    /// Gets a value indicating whether the window was maximized the last time it was not minimized.
    /// </summary>
    public bool WasMaximizedBeforeMinimize { get; private set; }

    /// <summary>
    /// Gets the state to give the window when restoring it from minimized.
    /// </summary>
    public WindowState RestoreState => WasMaximizedBeforeMinimize ? WindowState.Maximized : WindowState.Normal;

    private void OnStateChanged(object? sender, EventArgs e)
    {
        if (this.window.WindowState != WindowState.Minimized)
        {
            WasMaximizedBeforeMinimize = this.window.WindowState == WindowState.Maximized;
        }
    }

    private void OnClosing(object? sender, CancelEventArgs e)
    {
        if (e.Cancel)
        {
            return;
        }

        if (this.window.CapturePlacement(WasMaximizedBeforeMinimize) is { } placement)
        {
            this.savePlacement(placement);
        }
    }
}
